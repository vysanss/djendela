using System.Diagnostics;
using System.IO;
using Djendela.Engine;
using Djendela.Video;

namespace Djendela.Mirroring;

/// <summary>Mirroring iPhone lewat AirPlay, memakai UxPlay.</summary>
internal sealed class IPhoneSession(AppSettings settings) : MirrorSession
{
    private readonly ConnectionTracker _connection = new();
    private EngineProcess? _engine;
    private MirrorFailure? _knownProblem;
    private bool _blockedByFirewall;

    private static readonly MirrorHelp NotFoundHelp = new("PC ini nggak muncul di iPhone?",
        "1. Sambungkan iPhone dan PC ke Wi-Fi yang sama, jangan Wi-Fi tamu.\n"
        + "2. Kalau Windows minta izin Firewall, klik Allow.\n"
        + "3. Matikan VPN di iPhone dan di PC.\n"
        + "4. Matikan Wi-Fi iPhone sebentar, lalu nyalakan lagi.\n"
        + "5. Masih nggak muncul? Cek setelan router. Matikan \"AP isolation\" atau \"client isolation\" kalau ada.");

    public override VideoProfile Profile { get; } = new("GstD3D", 1920, 1080, null);

    public override void Start()
    {
        var path = EngineLocator.UxPlay.Find(settings.EnginePath);
        if (path is null)
        {
            Fail(new("Mesin nggak ketemu",
                "File uxplay.exe nggak ada di tempat biasanya. Pilih lokasinya lewat tombol di bawah, lalu klik Mulai.",
                MirrorFix.PickEngine));
            return;
        }
        if (IsRunning("uxplay-windows"))
        {
            Fail(new("uxplay-windows lagi jalan",
                "Supaya nggak bentrok, tutup dulu: klik kanan ikonnya di pojok kanan bawah taskbar, pilih keluar. Habis itu klik Mulai lagi."));
            return;
        }

        try
        {
            _engine = new EngineProcess(CreateStartInfo(path), Job);
            _engine.Output += line => OnUi(() => OnOutput(line));
            _engine.ExitedUnexpectedly += code => OnUi(() => OnExited(code));
            _engine.Start();
        }
        catch (Exception ex)
        {
            Log.Write("app", "Mesin gagal dijalankan: " + ex);
            Fail(new("Mesin gagal dijalankan",
                "Coba klik Mulai sekali lagi. Pesan dari Windows: " + ex.Message, MirrorFix.OpenLogs));
            return;
        }
        RaiseEngineStarted(_engine.Id);
        ReportStatus();
        WatchFirewall(Path.GetFullPath(path));
    }

    /// <summary>Dicek berkala, supaya pesannya hilang sendiri setelah izinnya dibetulkan.</summary>
    private async void WatchFirewall(string exePath)
    {
        while (!Disposed)
        {
            if (_connection.ClientName is null)
            {
                var blocked = await Task.Run(() => FirewallCheck.IsBlocked(exePath));
                if (Disposed) return;
                if (blocked != _blockedByFirewall)
                {
                    _blockedByFirewall = blocked;
                    Log.Write("app", blocked ? "Mesin diblokir Firewall" : "Mesin sudah diizinkan Firewall");
                    ReportStatus();
                }
            }
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }

    protected override void Stop()
    {
        RaiseEngineStopping();
        _engine?.Dispose();
        _engine = null;
    }

    private void OnOutput(string line)
    {
        var before = (_connection.ClientName, _connection.HasAudio);
        _connection.Read(line);
        if (before != (_connection.ClientName, _connection.HasAudio)) ReportStatus();

        if (line.Contains("No DNS-SD Server found") || line.Contains("dnssd_register") || line.Contains("dnssd library"))
            _knownProblem = new("Layanan mDNS Windows nggak jalan",
                "Tanpa layanan ini, iPhone nggak bisa nemu PC-mu. Restart PC dulu, lalu coba lagi. "
                + "Kalau masih sama, buka Services lewat tombol di bawah dan pastikan \"DNS Client\" berstatus Running.", MirrorFix.OpenServices);
        else if (line.Contains("kDNSServiceErr_NameConflict"))
            _knownProblem = new("Ada aplikasi AirPlay lain yang jalan",
                "Tutup dulu aplikasi AirPlay lain di PC ini, lalu klik Mulai lagi.");
    }

    private void OnExited(int code)
    {
        Log.Write("app", "Mesin berhenti sendiri, kode " + code);
        Fail(_knownProblem ?? new("Mesin berhenti sendiri",
            "Klik Mulai buat coba lagi. Kalau terus begini, lihat catatannya di folder log.", MirrorFix.OpenLogs));
    }

    private void ReportStatus()
    {
        var name = _connection.ClientName;
        if (_connection.HasAudio)
            Report(new(MirrorState.Connected, "Suara iPhone diputar di PC",
                "Buat nampilin layarnya juga, buka Control Center di iPhone lalu ketuk Screen Mirroring.", name));
        else if (_blockedByFirewall && name is null)
            Report(new(MirrorState.Waiting, "Diblokir Windows Firewall",
                "Kalau Windows lagi minta izin, klik Allow. Kalau nggak ada pertanyaannya, buka setelannya lewat tombol di bawah, "
                + "klik \"Change settings\", cari uxplay.exe, centang Private dan Public, lalu klik OK. Firewall-nya jangan dimatikan.",
                Fix: MirrorFix.OpenFirewall));
        else
            Report(new(MirrorState.Waiting, "Menunggu iPhone",
                $"Di iPhone, buka Control Center, ketuk Screen Mirroring, lalu pilih \"{settings.DeviceName}\".",
                name, NotFoundHelp));
    }

    private ProcessStartInfo CreateStartInfo(string exePath)
    {
        var engineDir = Path.GetDirectoryName(Path.GetFullPath(exePath))!;

        // File opsi kosong milik sendiri, supaya ~/.uxplayrc milik user tidak ikut kebaca.
        File.WriteAllText(Path.Combine(AppPaths.Data, "engine.rc"), "# dibuat oleh djendela\n");

        var info = new ProcessStartInfo(exePath) { WorkingDirectory = AppPaths.Data };
        string[] args =
        [
            "-rc", "engine.rc",
            "-n", settings.DeviceName, "-nh",
            // Opsi diisi supaya UxPlay tidak menyalakan Alt+Enter bawaannya.
            "-vs", "d3d11videosink force-aspect-ratio=true",
            "-as", "wasapi2sink",
            "-fps", "60",
            "-nofreeze",
        ];
        foreach (var arg in args) info.ArgumentList.Add(arg);
        if (settings.EngineDebug)
        {
            info.ArgumentList.Add("-d");
            info.ArgumentList.Add("1"); // 1 = tanpa isi paket
        }

        info.Environment["PATH"] = engineDir + ";" + Environment.GetEnvironmentVariable("PATH");
        info.Environment["GST_PLUGIN_PATH"] = Path.Combine(engineDir, "lib", "gstreamer-1.0");
        info.Environment["GST_PLUGIN_SYSTEM_PATH"] = "";
        info.Environment["GST_REGISTRY"] = Path.Combine(AppPaths.Data, "gst-registry.bin");
        info.Environment["GST_REGISTRY_FORK"] = "no";
        return info;
    }

    private static bool IsRunning(string processName)
    {
        var found = Process.GetProcessesByName(processName);
        foreach (var process in found) process.Dispose();
        return found.Length > 0;
    }
}
