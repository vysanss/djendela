using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Djendela.Video;

/// <summary>
/// Wadah untuk jendela video milik proses mesin. Jendela itu dicari berdasarkan PID,
/// lalu ditempel ke sini. Kalau hilang (iPhone putus) dan muncul lagi, ditempel ulang.
/// </summary>
internal sealed partial class VideoHost : HwndHost
{
    private const int OffScreen = -32000;
    private const int GwlStyle = -16;
    private static readonly nint WsPopup = unchecked((nint)0x80000000L);
    private const nint WsChild = 0x40000000, WsVisible = 0x10000000, WsClip = 0x06000000;
    private static readonly nint TopLevelStyles = unchecked((nint)0x80CF0000L); // popup, caption, bingkai, tombol
    private const uint EventObjectShow = 0x8002;
    private const uint SwpNoZOrder = 0x4, SwpNoActivate = 0x10, SwpFrameChanged = 0x20, SwpAsync = 0x4000;

    private readonly DispatcherTimer _timer;
    private readonly WinEventProc _onWindowShown; // disimpan supaya tidak dibuang GC
    private nint _container, _video, _hook;
    private int _processId;
    private VideoProfile? _profile;
    private bool _capturing, _acceptsMouse;

    /// <summary>True saat video tertempel, false saat hilang.</summary>
    public event Action<bool>? VideoChanged;

    /// <summary>
    /// True kalau klik diteruskan ke jendela video. Kalau false, jendelanya dinonaktifkan.
    /// Tombol keyboard selalu masuk ke djendela, karena jendela video tidak pernah diberi fokus.
    /// </summary>
    public bool AcceptsMouse
    {
        get => _acceptsMouse;
        set
        {
            _acceptsMouse = value;
            if (_video != 0) EnableWindow(_video, value);
        }
    }

    public VideoHost()
    {
        _onWindowShown = (_, _, hwnd, objectId, _, _, _) =>
        {
            if (objectId == 0) TryAttach(hwnd);
        };
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => Refresh();
    }

    public void Watch(int processId, VideoProfile profile)
    {
        Unwatch();
        _profile = profile;
        _processId = processId;
        // Dipanggil Windows begitu jendela video muncul, jadi tidak sempat melayang sendiri.
        _hook = SetWinEventHook(EventObjectShow, EventObjectShow, 0, _onWindowShown, (uint)processId, 0, 0);
        _timer.Start();
    }

    public void Unwatch()
    {
        _timer.Stop();
        if (_hook != 0) UnhookWinEvent(_hook);
        _hook = 0;
        _processId = 0;
        Detach();
        SetVideo(0);
    }

    /// <summary>
    /// Ambil gambar video pada ukuran aslinya, sekecil apa pun jendela djendela.
    /// Video dilepas sebentar ke luar layar, karena selama menempel Windows hanya bisa
    /// memberikan gambar seluruh jendela djendela, lengkap dengan tombol-tombolnya.
    /// </summary>
    public async Task<BitmapSource?> CaptureAsync()
    {
        var video = _video;
        if (video == 0 || _capturing || _profile is not { } profile) return null;
        _capturing = true;
        try
        {
            SetParent(video, 0);
            SetWindowLongPtrW(video, GwlStyle, (GetWindowLongPtrW(video, GwlStyle) & ~WsChild) | WsPopup);
            SetWindowPos(video, 0, OffScreen, 0, profile.FrameWidth, profile.FrameHeight,
                SwpNoZOrder | SwpNoActivate | SwpFrameChanged | SwpAsync);
            await Task.Delay(250); // beri waktu mesin menggambar ulang
            var frame = await Task.Run(() => WindowCapture.Capture(video));
            return frame is null ? null : FrameCrop.RemoveBars(frame, profile.BarColor);
        }
        finally
        {
            _capturing = false;
            // Bisa saja iPhone putus atau mesin dihentikan selama menunggu.
            if (_video == video && IsWindow(video)) Embed(video);
        }
    }

    protected override HandleRef BuildWindowCore(HandleRef parent)
    {
        _container = CreateWindowExW(0, "Static", "", (uint)(WsChild | WsVisible | WsClip),
            0, 0, 1, 1, parent.Handle, 0, 0, 0);
        if (_container == 0) throw new Win32Exception();
        return new HandleRef(this, _container);
    }

    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        Unwatch();
        DestroyWindow(hwnd.Handle);
        _container = 0;
    }

    protected override void OnWindowPositionChanged(System.Windows.Rect bounds)
    {
        base.OnWindowPositionChanged(bounds);
        Fit();
    }

    private void Refresh()
    {
        if (_video != 0 && !IsWindow(_video)) SetVideo(0);
        if (_video == 0) EnumWindows((hwnd, _) => !TryAttach(hwnd), 0);
        else Fit();
    }

    private bool TryAttach(nint hwnd)
    {
        if (_video != 0 || _container == 0 || _processId == 0 || !IsVideoWindow(hwnd)) return false;

        if (!Embed(hwnd)) return false;
        EnableWindow(hwnd, _acceptsMouse);
        SetVideo(hwnd);
        return true;
    }

    private bool Embed(nint hwnd)
    {
        var style = GetWindowLongPtrW(hwnd, GwlStyle);
        SetWindowLongPtrW(hwnd, GwlStyle, (style & ~TopLevelStyles) | WsChild);
        if (SetParent(hwnd, _container) == 0)
        {
            Log.Write("video", "Gagal menempel, kode " + Marshal.GetLastPInvokeError());
            SetWindowLongPtrW(hwnd, GwlStyle, style);
            return false;
        }
        Fit(force: true);
        return true;
    }

    /// <summary>
    /// Lepas jendela video sebelum mesin dimatikan. Kalau masih menempel, mesin menunggu thread UI djendela
    /// saat menutup jendelanya, sementara thread UI menunggu mesin berhenti.
    /// </summary>
    private void Detach()
    {
        if (_video == 0 || !IsWindow(_video)) return;
        ShowWindow(_video, 0);
        SetParent(_video, 0);
    }

    private unsafe bool IsVideoWindow(nint hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        if (pid != _processId || !IsWindowVisible(hwnd)) return false;
        var buffer = stackalloc char[64];
        var name = new string(buffer, 0, GetClassNameW(hwnd, buffer, 64));
        return _profile is not null && name.StartsWith(_profile.WindowClass, StringComparison.OrdinalIgnoreCase);
    }

    private void SetVideo(nint hwnd)
    {
        if (_video == hwnd) return;
        _video = hwnd;
        Log.Write("video", hwnd != 0 ? "Jendela video ditempel" : "Jendela video hilang");
        VideoChanged?.Invoke(hwnd != 0);
    }

    private void Fit(bool force = false)
    {
        if (_capturing || _video == 0 || !GetClientRect(_container, out var area) || !GetWindowRect(_video, out var video)) return;
        var (width, height) = (area.Right - area.Left, area.Bottom - area.Top);
        GetWindowRect(_container, out var origin);
        if (!force && video.Left == origin.Left && video.Top == origin.Top
            && video.Right - video.Left == width && video.Bottom - video.Top == height) return;
        // Async: kalau mesin macet, djendela tidak ikut macet.
        SetWindowPos(_video, 0, 0, 0, width, height, SwpNoZOrder | SwpNoActivate | SwpFrameChanged | SwpAsync);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int objectId, int childId, uint thread, uint time);
    private delegate bool EnumProc(nint hwnd, nint param);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint param);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint module, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern unsafe int GetClassNameW(nint hwnd, char* name, int max);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint hwnd, int index);
    [DllImport("user32.dll")] private static extern nint SetWindowLongPtrW(nint hwnd, int index, nint value);
    [DllImport("user32.dll", SetLastError = true)] private static extern nint SetParent(nint child, nint parent);
    [DllImport("user32.dll")] private static extern bool EnableWindow(nint hwnd, bool enable);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint hwnd, int command);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint hwnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out NativeRect rect);
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style,
        int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint hwnd);
}
