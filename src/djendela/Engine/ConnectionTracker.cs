using System.Text.RegularExpressions;

namespace Djendela.Engine;

/// <summary>Membaca keluaran UxPlay untuk tahu iPhone mana yang tersambung.</summary>
internal sealed partial class ConnectionTracker
{
    private readonly HashSet<string> _sockets = [];

    /// <summary>Nama iPhone, misalnya "iPhone Budi". Null kalau tidak ada yang tersambung.</summary>
    public string? ClientName { get; private set; }

    /// <summary>iPhone sedang mengirim suara.</summary>
    public bool HasAudio { get; private set; }

    public void Read(string line)
    {
        if (Accepted().Match(line) is { Success: true } opened)
        {
            _sockets.Add(opened.Groups[1].Value);
        }
        else if (Closed().Match(line) is { Success: true } closed)
        {
            _sockets.Remove(closed.Groups[1].Value);
            if (_sockets.Count == 0) Reset();
        }
        else if (Request().Match(line) is { Success: true } request)
        {
            ClientName = request.Groups[1].Value;
        }
        else if (line.StartsWith("start audio connection", StringComparison.Ordinal))
        {
            HasAudio = true;
        }
    }

    public void Reset()
    {
        _sockets.Clear();
        ClientName = null;
        HasAudio = false;
    }

    [GeneratedRegex(@"^Accepted \S+ client on socket (\d+)")]
    private static partial Regex Accepted();

    [GeneratedRegex(@"^Connection closed on socket (\d+)")]
    private static partial Regex Closed();

    // Contoh: connection request from iPhone Budi (iPhone14,5) with deviceID = ...
    [GeneratedRegex(@"^connection request from (.+) \([^()]*\) with deviceID")]
    private static partial Regex Request();
}
