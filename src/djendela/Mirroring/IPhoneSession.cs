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
    private string? _lastEngineError;

    public override VideoProfile Profile { get; } = new("GstD3D", 1920, 1080, null);

    public override void Start()
    {
        var path = EngineLocator.UxPlay.Find(settings.EnginePath);
        if (path is null)
        {
            Fail(new("Mesin nggak ketemu",
                "File uxplay.exe nggak ada di tempat biasanya. Pilih lokasinya lewat tombol di bawah, lalu klik Mulai.",
                EngineMissing: true));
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
            Fail(new("Mesin gagal dijalankan", ex.Message));
            return;
        }
        RaiseEngineStarted(_engine.Id);
        ReportStatus();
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
            _lastEngineError = "Layanan Bonjour kayaknya lagi mati, jadi iPhone nggak bisa nemu PC ini. "
                + "Buka aplikasi Services di Windows, cari \"Bonjour Service\", lalu klik Start.";
    }

    private void OnExited(int code)
    {
        Log.Write("app", "Mesin berhenti sendiri, kode " + code);
        Fail(new("Mesin berhenti sendiri",
            _lastEngineError ?? $"Klik Mulai buat coba lagi. Kalau terus begini, cek log di {AppPaths.Logs}"));
    }

    private void ReportStatus() => Report(_connection.HasAudio
        ? new(MirrorState.Connected, "Suara iPhone diputar di PC",
            "Buat nampilin layarnya juga, buka Control Center di iPhone lalu ketuk Screen Mirroring.",
            _connection.ClientName)
        : new(MirrorState.Waiting, "Menunggu iPhone",
            $"Di iPhone, buka Control Center, ketuk Screen Mirroring, lalu pilih \"{settings.DeviceName}\".\n"
            + "Pastikan iPhone dan PC ada di jaringan yang sama. Kalau Windows minta izin Firewall, klik Allow.",
            _connection.ClientName));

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
