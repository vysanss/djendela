using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Djendela.Engine;

/// <summary>Menjalankan satu proses mesin (uxplay, scrcpy, adb) dan mematikannya lagi.</summary>
internal sealed partial class EngineProcess : IDisposable
{
    private readonly JobObject _job;
    private readonly bool _stopWithCtrlC;
    private readonly string _name;
    private readonly Process _process;
    private bool _stopping;

    /// <summary>Satu baris keluaran mesin. Dipanggil dari thread latar.</summary>
    public event Action<string>? Output;

    /// <summary>Mesin berhenti sendiri (bukan karena Stop). Dipanggil dari thread latar.</summary>
    public event Action<int>? ExitedUnexpectedly;

    public int Id { get; private set; }

    /// <param name="stopWithCtrlC">False kalau prosesnya aman langsung dimatikan.</param>
    public EngineProcess(ProcessStartInfo info, JobObject job, bool stopWithCtrlC = true)
    {
        _job = job;
        _stopWithCtrlC = stopWithCtrlC;
        _name = Path.GetFileNameWithoutExtension(info.FileName);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.StandardOutputEncoding = Encoding.UTF8;
        info.StandardErrorEncoding = Encoding.UTF8;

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
        Log.Write("app", $"{_name} jalan: {_process.StartInfo.FileName} (PID {Id})");
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    /// <summary>Minta mesin berhenti baik-baik (Ctrl+C), lalu paksa kalau tidak menurut.</summary>
    public void Stop()
    {
        if (_stopping) return;
        _stopping = true;
        if (Id == 0 || _process.HasExited) return;

        var graceful = _stopWithCtrlC && SendCtrlC();
        if (!graceful)
        {
            _process.Kill();
            _process.WaitForExit(2000);
        }
        Log.Write("app", $"{_name} {(graceful ? "berhenti normal" : "dimatikan")}");
    }

    /// <summary>Matikan paksa mesin yang macet. Tetap dilaporkan lewat ExitedUnexpectedly.</summary>
    public void Kill()
    {
        try
        {
            _process.Kill();
        }
        catch (InvalidOperationException) { } // sudah berhenti atau sudah dilepas
    }

    public void Dispose()
    {
        Stop();
        _process.Dispose();
    }

    private void OnData(object sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Data)) return;
        Log.Write(_name, e.Data);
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
