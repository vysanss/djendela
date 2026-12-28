using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Djendela.Engine;

/// <summary>Menjalankan satu proses uxplay.exe milik djendela dan mematikannya lagi.</summary>
internal sealed partial class EngineProcess : IDisposable
{
    private readonly JobObject _job = new();
    private readonly Process _process;
    private bool _stopping;

    /// <summary>Satu baris keluaran mesin. Dipanggil dari thread latar.</summary>
    public event Action<string>? Output;

    /// <summary>Mesin berhenti sendiri (bukan karena Stop). Dipanggil dari thread latar.</summary>
    public event Action<int>? ExitedUnexpectedly;

    public int Id { get; private set; }

    public EngineProcess(string exePath, string deviceName, bool debug)
    {
        var engineDir = Path.GetDirectoryName(Path.GetFullPath(exePath))!;

        // File opsi kosong milik sendiri, supaya ~/.uxplayrc milik user tidak ikut kebaca.
        File.WriteAllText(Path.Combine(AppPaths.Data, "engine.rc"), "# dibuat oleh djendela\n");

        var info = new ProcessStartInfo(exePath)
        {
            WorkingDirectory = AppPaths.Data,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        string[] args =
        [
            "-rc", "engine.rc",
            "-n", deviceName, "-nh",
            // Opsi diisi supaya UxPlay tidak menyalakan Alt+Enter bawaannya.
            "-vs", "d3d11videosink force-aspect-ratio=true",
            "-as", "wasapi2sink",
            "-fps", "60",
            "-nofreeze",
        ];
        if (debug) args = [.. args, "-d", "1"]; // 1 = tanpa isi paket
        foreach (var arg in args) info.ArgumentList.Add(arg);

        info.Environment["PATH"] = engineDir + ";" + Environment.GetEnvironmentVariable("PATH");
        info.Environment["GST_PLUGIN_PATH"] = Path.Combine(engineDir, "lib", "gstreamer-1.0");
        info.Environment["GST_PLUGIN_SYSTEM_PATH"] = "";
        info.Environment["GST_REGISTRY"] = Path.Combine(AppPaths.Data, "gst-registry.bin");
        info.Environment["GST_REGISTRY_FORK"] = "no";

        _process = new Process { StartInfo = info, EnableRaisingEvents = true };
        _process.OutputDataReceived += OnData;
        _process.ErrorDataReceived += OnData;
        _process.Exited += (_, _) =>
        {
            if (!_stopping) ExitedUnexpectedly?.Invoke(_process.ExitCode);
        };
    }

    public void Start()
    {
        // Status "abaikan Ctrl+C" bisa terwarisi dari program yang membuka djendela, lalu menurun ke mesin.
        SetConsoleCtrlHandler(0, false);
        _process.Start();
        Id = _process.Id;
        try
        {
            _job.Add(_process);
        }
        catch
        {
            _stopping = true;
            _process.Kill();
            throw;
        }
        Log.Write("app", $"Mesin jalan: {_process.StartInfo.FileName} (PID {Id})");
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    /// <summary>Minta mesin berhenti baik-baik (Ctrl+C), lalu paksa kalau tidak menurut.</summary>
    public void Stop()
    {
        if (_stopping) return;
        _stopping = true;
        if (Id == 0 || _process.HasExited) return;

        var graceful = SendCtrlC();
        if (!graceful)
        {
            _process.Kill();
            _process.WaitForExit(2000);
        }
        Log.Write("app", graceful ? "Mesin berhenti normal" : "Mesin dihentikan paksa");
    }

    public void Dispose()
    {
        Stop();
        _job.Dispose();
        _process.Dispose();
    }

    private void OnData(object sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Data)) return;
        Log.Write("uxplay", e.Data);
        Output?.Invoke(e.Data);
    }

    /// <summary>True kalau mesin benar-benar berhenti setelah diminta.</summary>
    private bool SendCtrlC()
    {
        FreeConsole();
        if (!AttachConsole((uint)Id)) return false;
        // djendela ikut menempel ke console mesin, jadi abaikan Ctrl+C untuk diri sendiri dulu.
        SetConsoleCtrlHandler(0, true);
        try
        {
            return GenerateConsoleCtrlEvent(0, 0) && _process.WaitForExit(2000);
        }
        finally
        {
            FreeConsole();
            SetConsoleCtrlHandler(0, false);
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GenerateConsoleCtrlEvent(uint ctrlEvent, uint processGroupId);
}
