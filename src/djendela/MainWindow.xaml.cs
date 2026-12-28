using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using Djendela.Engine;
using Djendela.Mirroring;
using Microsoft.Win32;

namespace Djendela;

public partial class MainWindow : Window
{
    private enum State { Off, Waiting, Connected, Error }

    private const string ControlHint = "Klik = ketuk, klik kanan = kembali,\nklik tengah = beranda";

    private readonly AppSettings _settings = AppSettings.Load();
    private MirrorSession? _session;
    private MirrorStatus? _status;
    private bool _videoVisible;
    private bool _fullscreen;
    private bool _controlHintShown;
    private MirrorFix _fix;
    private MirrorHelp? _help;
    private WindowState _stateBeforeFullscreen;
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.5) };

    public MainWindow()
    {
        Theme.Apply(_settings.Theme);
        Theme.Attach(this);
        InitializeComponent();
        Width = Math.Clamp(_settings.WindowWidth, MinWidth, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(_settings.WindowHeight, MinHeight, SystemParameters.WorkArea.Height);
        Topmost = _settings.AlwaysOnTop;
        TopmostButton.IsChecked = Topmost;
        ControlButton.IsChecked = _settings.ControlAndroid;
        (_settings.UseAndroid ? AndroidOption : IPhoneOption).IsChecked = true;
        (_settings.Theme switch
        {
            ThemeChoice.Light => ThemeLight,
            ThemeChoice.Dark => ThemeDark,
            _ => ThemeWindows,
        }).IsChecked = true;
        Video.VideoChanged += OnVideoChanged;
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            Toast.IsOpen = false;
        };
        ShowOff();
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        if (_session is null) StartSession();
        else
        {
            StopSession();
            ShowOff();
        }
    }

    private void StartSession()
    {
        MirrorSession session = _settings.UseAndroid ? new AndroidSession(_settings) : new IPhoneSession(_settings);
        _session = session;
        _status = null;
        _controlHintShown = false;
        Video.AcceptsMouse = _settings.UseAndroid && _settings.ControlAndroid;
        session.EngineStarted += pid => Video.Watch(pid, session.Profile);
        session.EngineStopping += Video.Unwatch;
        session.Notice += ShowToast;
        session.StatusChanged += status =>
        {
            if (session != _session) return;
            _status = status;
            ShowRunning();
        };
        session.Failed += failure =>
        {
            if (session != _session) return;
            StopSession();
            Log.Write("app", "Masalah: " + failure.Title);
            Show(State.Error, failure.Title, failure.Body, fix: failure.Fix);
        };
        session.Start();
    }

    private void StopSession()
    {
        var session = _session;
        _session = null;
        session?.Dispose();
    }

    private void OnSourceChanged(object sender, RoutedEventArgs e)
    {
        var android = AndroidOption.IsChecked == true;
        if (!IsInitialized || android == _settings.UseAndroid) return;
        _settings.UseAndroid = android;
        _settings.Save();
        ShowOff();
    }

    private void OnThemeChanged(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        _settings.Theme = ThemeLight.IsChecked == true ? ThemeChoice.Light
            : ThemeDark.IsChecked == true ? ThemeChoice.Dark : ThemeChoice.Windows;
        _settings.Save();
        Theme.Apply(_settings.Theme);
    }

    private void OnWifi(object sender, RoutedEventArgs e) => (_session as AndroidSession)?.SwitchToWifi();

    private void OnVideoChanged(bool visible)
    {
        _videoVisible = visible;
        Video.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
        ScreenshotButton.IsEnabled = visible;
        ShowRunning();
        if (!visible || !Video.AcceptsMouse || _controlHintShown) return;
        _controlHintShown = true;
        ShowToast(ControlHint);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.F11 when !e.IsRepeat:
                SetFullscreen(!_fullscreen);
                break;
            case Key.Escape when _fullscreen:
                SetFullscreen(false);
                break;
            case Key.F12 when !e.IsRepeat:
                TakeScreenshot();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void OnFullscreen(object sender, RoutedEventArgs e) => SetFullscreen(true);

    private void SetFullscreen(bool on)
    {
        if (on == _fullscreen) return;
        _fullscreen = on;
        ControlBar.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        if (on)
        {
            _stateBeforeFullscreen = WindowState;
            // Harus Normal dulu: jendela yang sudah maximize tidak akan menutupi taskbar.
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            ShowToast("Tekan Esc buat keluar dari layar penuh");
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = _stateBeforeFullscreen;
            Toast.IsOpen = false;
        }
    }

    private void OnControl(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || _settings.ControlAndroid == ControlButton.IsChecked) return;
        _settings.ControlAndroid = ControlButton.IsChecked == true;
        _settings.Save();
        Video.AcceptsMouse = _settings.UseAndroid && _settings.ControlAndroid;
        ShowToast(_settings.ControlAndroid ? ControlHint : "Kontrol mouse dimatikan");
    }

    private void OnTopmost(object sender, RoutedEventArgs e)
    {
        Topmost = TopmostButton.IsChecked == true;
        _settings.AlwaysOnTop = Topmost;
        _settings.Save();
    }

    private void OnScreenshot(object sender, RoutedEventArgs e) => TakeScreenshot();

    private async void TakeScreenshot()
    {
        if (!_videoVisible || !ScreenshotButton.IsEnabled) return;
        ScreenshotButton.IsEnabled = false;
        try
        {
            if (await Video.CaptureAsync() is not { } image)
            {
                ShowToast("Screenshot gagal. Coba sekali lagi, ya.");
                return;
            }
            var path = await Task.Run(() => Screenshots.Save(image));
            Log.Write("app", $"Screenshot {image.PixelWidth}x{image.PixelHeight}: {path}");
            ShowToast("Screenshot tersimpan di Pictures\\djendela");
        }
        catch (Exception ex)
        {
            Log.Write("app", "Screenshot gagal: " + ex);
            ShowToast("Screenshot gagal disimpan. Cek sisa ruang dan izin folder Pictures.");
        }
        finally
        {
            ScreenshotButton.IsEnabled = _videoVisible;
        }
    }

    private void ShowToast(string text)
    {
        ToastText.Text = text;
        Toast.IsOpen = true;
        _toastTimer.Stop();
        _toastTimer.Interval = TimeSpan.FromSeconds(Math.Max(2.5, text.Length * 0.06));
        _toastTimer.Start();
    }

    private void OnRename(object sender, RoutedEventArgs e)
    {
        var dialog = new RenameWindow(_settings.DeviceName, willDisconnect: _session is not null) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.NewName == _settings.DeviceName) return;

        _settings.DeviceName = dialog.NewName;
        _settings.Save();
        Log.Write("app", "Nama perangkat diganti");

        // Nama hanya dibaca mesin saat mulai. Status dicek lagi karena mesin bisa saja mati selama dialog terbuka.
        if (_session is null) return;
        StopSession();
        StartSession();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        var size = RestoreBounds;
        if (size.IsEmpty) return;
        _settings.WindowWidth = size.Width;
        _settings.WindowHeight = size.Height;
        _settings.Save();
    }

    private void OnHelp(object sender, RoutedEventArgs e) =>
        HelpPanel.Visibility = HelpPanel.IsVisible ? Visibility.Collapsed : Visibility.Visible;

    private void OnFix(object sender, RoutedEventArgs e)
    {
        switch (_fix)
        {
            case MirrorFix.PickEngine:
                PickEngine();
                break;
            case MirrorFix.OpenFirewall:
                Open("control.exe", "/name Microsoft.WindowsFirewall /page pageConfigureApps");
                break;
            case MirrorFix.OpenServices:
                Open("services.msc");
                break;
            case MirrorFix.OpenLogs:
                Open(AppPaths.Logs);
                break;
        }
    }

    private void Open(string target, string arguments = "")
    {
        try
        {
            Process.Start(new ProcessStartInfo(target, arguments) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex) // termasuk kalau user menolak izin admin
        {
            Log.Write("app", $"{target} gagal dibuka: {ex.Message}");
            ShowToast("Nggak jadi dibuka. Coba klik lagi, ya.");
        }
    }

    private void PickEngine()
    {
        var engine = _settings.UseAndroid ? EngineLocator.Scrcpy : EngineLocator.UxPlay;
        var dialog = new OpenFileDialog
        {
            Title = "Pilih " + engine.ExeName,
            Filter = "Mesin djendela|" + engine.ExeName,
        };
        if (dialog.ShowDialog(this) != true) return;
        if (_settings.UseAndroid) _settings.ScrcpyPath = dialog.FileName;
        else _settings.EnginePath = dialog.FileName;
        _settings.Save();
        ShowOff();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        StopSession();
        Log.Write("app", "djendela ditutup");
    }

    private void ShowOff() => Show(State.Off, "layar HP-mu, di PC-mu",
        _settings.UseAndroid ? "Klik Mulai, lalu colok HP pakai kabel USB." : "Klik Mulai, lalu sambungkan iPhone-mu.",
        _settings.UseAndroid ? AndroidSession.SetupHelp : null);

    private void ShowRunning()
    {
        if (_session is null || _status is not { } status) return;
        if (_videoVisible) Show(State.Connected, "", "");
        else Show(status.State == MirrorState.Connected ? State.Connected : State.Waiting,
            status.Title, status.Body, status.Help, status.Fix);
    }

    private void Show(State state, string title, string body, MirrorHelp? help = null, MirrorFix fix = MirrorFix.None)
    {
        var android = _settings.UseAndroid;
        var (label, dot) = state switch
        {
            State.Waiting => (android ? "Menunggu Android" : "Menunggu iPhone", "DotWaiting"),
            State.Connected => ("Tersambung", "DotConnected"),
            State.Error => ("Ada masalah", "DotError"),
            _ => ("Mati", "DotOff"),
        };
        StatusText.Text = label;
        StatusDot.SetResourceReference(Shape.FillProperty, dot);
        var device = state == State.Connected ? _status?.DeviceName : null;
        StatusDetail.Text = device;
        StatusDetail.ToolTip = device;
        StatusDetail.Visibility = VisibleIf(device is not null);
        MessageTitle.Text = title;
        MessageBody.Text = body;

        _fix = fix;
        FixButton.Content = fix switch
        {
            MirrorFix.PickEngine => "Pilih lokasi mesin...",
            MirrorFix.OpenFirewall => "Buka setelan Firewall",
            MirrorFix.OpenServices => "Buka Services",
            _ => "Buka folder log",
        };
        FixButton.Visibility = VisibleIf(fix != MirrorFix.None);

        // Status bisa dikirim berulang, jadi bantuan yang sedang dibaca jangan ikut tertutup.
        if (help != _help)
        {
            _help = help;
            HelpText.Text = help?.Answer;
            HelpButton.Content = help?.Question;
            HelpPanel.Visibility = Visibility.Collapsed;
        }
        HelpButton.Visibility = VisibleIf(help is not null);

        var running = _session is not null;
        ToggleButton.Content = running ? "Berhenti" : "Mulai";
        ToggleButton.SetResourceReference(StyleProperty, running ? "SecondaryButton" : "PrimaryButton");
        // Jenis HP cuma bisa diganti saat mirroring mati.
        SourcePanel.Visibility = VisibleIf(!running);
        ThemePanel.Visibility = VisibleIf(!running);
        RenameButton.Visibility = VisibleIf(!android);
        // Dua tombol ini cuma berguna selagi HP Android tersambung.
        var connected = android && state == State.Connected;
        ControlButton.Visibility = VisibleIf(connected);
        WifiButton.Visibility = VisibleIf(connected && (_session as AndroidSession)?.Current is { IsWifi: false });
    }

    private static Visibility VisibleIf(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
