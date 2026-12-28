using System.Windows.Threading;
using Djendela.Engine;
using Djendela.Video;

namespace Djendela.Mirroring;

internal enum MirrorState { Waiting, Connected }

/// <summary>Bantuan yang muncul kalau pertanyaannya diklik.</summary>
internal sealed record MirrorHelp(string Question, string Answer);

/// <summary>Tombol yang ditawarkan di bawah pesan masalah.</summary>
internal enum MirrorFix { None, PickEngine, OpenFirewall, OpenServices, OpenLogs }

/// <summary>Keadaan sesi. Title dan Body tampil selama video belum ada.</summary>
internal sealed record MirrorStatus(MirrorState State, string Title, string Body, string? DeviceName = null,
    MirrorHelp? Help = null, MirrorFix Fix = MirrorFix.None);

/// <summary>Masalah yang menghentikan sesi.</summary>
internal sealed record MirrorFailure(string Title, string Body, MirrorFix Fix = MirrorFix.None);

/// <summary>
/// Satu sesi mirroring, dari Mulai sampai Berhenti. Semua event dipanggil di thread UI.
/// Semua proses yang dijalankan masuk ke satu job object, jadi tidak ada yang tertinggal.
/// </summary>
internal abstract class MirrorSession : IDisposable
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    protected JobObject Job { get; } = new();

    protected bool Disposed { get; private set; }

    public abstract VideoProfile Profile { get; }

    public event Action<MirrorStatus>? StatusChanged;
    public event Action<MirrorFailure>? Failed;

    /// <summary>Mesin video mulai jalan, dengan PID-nya.</summary>
    public event Action<int>? EngineStarted;

    /// <summary>Mesin video akan atau sudah berhenti.</summary>
    public event Action? EngineStopping;

    /// <summary>Pesan singkat untuk user.</summary>
    public event Action<string>? Notice;

    public abstract void Start();

    protected abstract void Stop();

    public void Dispose()
    {
        if (Disposed) return;
        Disposed = true;
        Stop();
        Job.Dispose();
    }

    protected void OnUi(Action action) => _dispatcher.BeginInvoke(() =>
    {
        if (!Disposed) action();
    });

    protected void Report(MirrorStatus status) => StatusChanged?.Invoke(status);
    protected void Fail(MirrorFailure failure) => Failed?.Invoke(failure);
    protected void RaiseEngineStarted(int pid) => EngineStarted?.Invoke(pid);
    protected void RaiseEngineStopping() => EngineStopping?.Invoke();
    protected void Notify(string text) => Notice?.Invoke(text);
}
