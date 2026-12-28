using System.Diagnostics;
using System.IO;
using Djendela.Engine;
using Djendela.Video;

namespace Djendela.Mirroring;

/// <summary>Mirroring Android lewat kabel USB atau Wi-Fi, memakai scrcpy.</summary>
internal sealed class AndroidSession(AppSettings settings) : MirrorSession
{
    private const int WifiPort = 5555;
    private const int MaxQuickFailures = 3;
    private const int ExitFailed = 1, ExitDisconnected = 2; // kode keluar scrcpy

    // Hampir hitam, tapi bisa dibedakan dari isi video saat screenshot dipotong.
    private const uint BarColor = 0x010203;

    // Batas ukuran video. Cukup tajam, dan tetap ringan lewat Wi-Fi.
    private const int MaxSize = 1920;

    public static readonly MirrorHelp SetupHelp = new("Pertama kali pakai Android?",
        "Nyalakan USB debugging dulu di HP:\n"
        + "1. Buka Settings > About phone, ketuk Build number 7 kali.\n"
        + "2. Buka Settings > Developer options, nyalakan USB debugging.\n"
        + "Letak menunya bisa sedikit beda tiap merek.");

    private static readonly MirrorHelp NotFoundHelp = new("HP-nya nggak kebaca?",
        "1. Pastikan USB debugging di HP sudah nyala: Settings > Developer options.\n"
        + "2. Coba kabel lain. Ada kabel yang cuma bisa ngecas.\n"
        + "3. Coba colokan USB lain di PC.\n"
        + "4. Tutup Android Studio kalau lagi kebuka.\n"
        + "5. Habis HP di-restart, sambungan Wi-Fi perlu dinyalakan lagi lewat kabel.");

    private readonly CancellationTokenSource _cancel = new();
    private Adb? _adb;
    private EngineProcess? _engine;
    private TaskCompletionSource<int>? _engineExit;
    private bool _wifiRequested, _preferWifi, _controlRefused;

    public override VideoProfile Profile { get; } = new("SDL", MaxSize, MaxSize, BarColor);

    /// <summary>HP yang sedang ditampilkan, null kalau belum ada.</summary>
    public AdbDevice? Current { get; private set; }

    public override async void Start()
    {
        var path = EngineLocator.Scrcpy.Find(settings.ScrcpyPath);
        if (path is null)
        {
            Fail(new("Mesin Android nggak ketemu",
                "File scrcpy.exe nggak ada di tempat biasanya. Pilih lokasinya lewat tombol di bawah, lalu klik Mulai.",
                MirrorFix.PickEngine));
            return;
        }

        try
        {
            ReportWaiting([]);
            _adb = new Adb(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "adb.exe"), Job);
            _adb.StartServer();
            await RunAsync(path, _adb, _cancel.Token);
        }
        catch (OperationCanceledException) { } // user menekan Berhenti
        catch (Exception ex)
        {
            Log.Write("app", "Sesi Android gagal: " + ex);
            if (!Disposed) Fail(new("Mesin Android gagal dijalankan",
                "Coba klik Mulai sekali lagi. Pesan dari Windows: " + ex.Message, MirrorFix.OpenLogs));
        }
    }

    /// <summary>Pindah dari kabel ke Wi-Fi.</summary>
    public void SwitchToWifi()
    {
        if (Current is not { IsWifi: false }) return;
        _wifiRequested = true;
        StopEngine();
    }

    protected override void Stop()
    {
        _cancel.Cancel();
        StopEngine();
        _adb?.Dispose();
    }

    private async Task RunAsync(string scrcpyPath, Adb adb, CancellationToken cancel)
    {
        var quickFailures = 0;
        while (true)
        {
            var device = await WaitForDeviceAsync(adb, cancel);
            Report(new(MirrorState.Waiting, $"Menyambungkan ke {device.Model ?? "Android"}",
                "Kalau layarnya nggak muncul juga, nyalakan dan buka kunci layar HP-nya.", device.Model));

            Current = device;
            var started = Stopwatch.StartNew();
            var code = await RunEngineAsync(scrcpyPath, adb, device, cancel);
            Current = null;
            cancel.ThrowIfCancellationRequested();

            if (_wifiRequested)
            {
                _wifiRequested = false;
                await EnableWifiAsync(adb, device, cancel);
                continue;
            }

            Log.Write("app", "scrcpy selesai, kode " + code);
            // HP putus di tengah jalan itu wajar, jadi tidak dihitung gagal.
            quickFailures = code != ExitDisconnected && started.Elapsed < TimeSpan.FromSeconds(15) ? quickFailures + 1 : 0;
            if (quickFailures == MaxQuickFailures)
            {
                Fail(new("Android nggak bisa ditampilkan",
                    "Cabut lalu colok lagi kabelnya, buka kunci layar HP, terus klik Mulai. "
                    + "Kalau terus begini, lihat catatannya di folder log.", MirrorFix.OpenLogs));
                return;
            }
            await Task.Delay(1000, cancel);
        }
    }

    private async Task<AdbDevice> WaitForDeviceAsync(Adb adb, CancellationToken cancel)
    {
        for (var attempt = 0; ; attempt++)
        {
            var devices = await adb.GetDevicesAsync(cancel);
            var ready = devices.Where(d => d.IsReady).OrderBy(d => d.IsWifi != _preferWifi).FirstOrDefault();
            if (ready is not null) return ready;

            ReportWaiting(devices);
            // HP yang pernah dipindah ke Wi-Fi dicoba lagi tanpa kabel.
            if (settings.AndroidAddress is { Length: > 0 } address && attempt % 3 == 0)
            {
                // Sambungan lama yang mati harus dilepas dulu, kalau tidak adb menganggapnya masih tersambung.
                if (devices.Any(d => d.Serial == address)) await adb.RunAsync(cancel, "disconnect", address);
                if (await adb.ConnectAsync(address, cancel)) continue;
            }
            await Task.Delay(1500, cancel);
        }
    }

    private async Task EnableWifiAsync(Adb adb, AdbDevice device, CancellationToken cancel)
    {
        Report(new(MirrorState.Waiting, "Pindah ke Wi-Fi", "Tunggu sebentar, kabelnya jangan dicabut dulu.", device.Model));

        if (await adb.GetWifiAddressAsync(device.Serial, cancel) is not { } ip)
        {
            Notify("Wi-Fi di HP kayaknya mati. Nyalakan dulu, ya.");
            return;
        }
        var address = $"{ip}:{WifiPort}";
        await adb.RunAsync(cancel, "-s", device.Serial, "tcpip", WifiPort.ToString());
        for (var attempt = 0; attempt < 6; attempt++)
        {
            await Task.Delay(1000, cancel);
            if (!await adb.ConnectAsync(address, cancel)) continue;
            if (!(await adb.GetDevicesAsync(cancel)).Any(d => d.Serial == address && d.IsReady)) continue;

            _preferWifi = true;
            settings.AndroidAddress = address;
            settings.Save();
            Notify("Sudah lewat Wi-Fi. Kabelnya boleh dicabut.");
            return;
        }
        Notify("Gagal pindah ke Wi-Fi. Pastikan HP dan PC ada di jaringan yang sama.");
    }

    private async Task<int> RunEngineAsync(string path, Adb adb, AdbDevice device, CancellationToken cancel)
    {
        var info = new ProcessStartInfo(path) { WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(path))! };
        string[] args =
        [
            "--serial=" + device.Serial,
            // Kiri = ketuk, kanan = kembali, tengah = beranda. Tombol lainnya diabaikan.
            "--mouse-bind=bh--",
            "--no-clipboard-autosync",    // isi clipboard HP dan PC tidak saling tersalin diam-diam
            "--max-size=" + MaxSize,
            "--window-title=djendela",
            "--window-borderless",
            "--window-x=-20000",          // muncul di luar layar dulu, lalu ditempel
            "--no-window-aspect-ratio-lock",
            $"--background-color=#{BarColor:x6}",
            "--no-terminal-title",
        ];
        foreach (var arg in args) info.ArgumentList.Add(arg);
        adb.Configure(info);

        var exit = _engineExit = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var engine = _engine = new EngineProcess(info, Job);
        engine.ExitedUnexpectedly += code => exit.TrySetResult(code);
        engine.Output += line =>
        {
            if (line.Contains("Server connection failed")) _ = EndIfStuckAsync(engine, exit, ExitFailed);
            else if (line.Contains("USB debugging (Security Settings)")) OnUi(NotifyControlRefused);
            else if (line.Contains("Device disconnected")) _ = EndIfStuckAsync(engine, exit, ExitDisconnected);
        };
        engine.Start();
        RaiseEngineStarted(engine.Id);
        try
        {
            return await exit.Task.WaitAsync(cancel);
        }
        finally
        {
            StopEngine();
        }
    }

    /// <summary>Beberapa merek, misalnya Xiaomi, punya izin terpisah untuk kontrol dari PC.</summary>
    private void NotifyControlRefused()
    {
        if (_controlRefused) return;
        _controlRefused = true;
        Notify("HP-nya nolak dikontrol. Di Developer options,\nnyalakan \"USB debugging (Security settings)\", lalu restart HP.");
    }

    /// <summary>scrcpy 5.2 bisa macet setelah melapor gagal, padahal seharusnya langsung keluar.</summary>
    private static async Task EndIfStuckAsync(EngineProcess engine, TaskCompletionSource<int> exit, int code)
    {
        await Task.WhenAny(exit.Task, Task.Delay(3000));
        if (!exit.TrySetResult(code)) return;
        Log.Write("app", "scrcpy macet setelah gagal, dimatikan paksa");
        engine.Kill();
    }

    private void StopEngine()
    {
        if (_engine is not { } engine) return;
        _engine = null;
        RaiseEngineStopping();
        engine.Dispose();
        _engineExit?.TrySetResult(0);
    }

    private void ReportWaiting(List<AdbDevice> devices) => Report(
        devices.Any(d => d.State is "unauthorized" or "authorizing")
            ? new(MirrorState.Waiting, "Izinkan di HP",
                "Buka kunci HP, lalu ketuk Allow di pertanyaan \"Allow USB debugging?\". "
                + "Centang \"Always allow\" biar nggak ditanya terus.")
            : new(MirrorState.Waiting, "Menunggu Android",
                "Colok HP pakai kabel USB."
                + (settings.AndroidAddress is null ? "" : " Kalau tadi sudah pindah ke Wi-Fi, tunggu sebentar."),
                Help: NotFoundHelp));
}
