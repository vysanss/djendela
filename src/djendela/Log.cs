using System.IO;

namespace Djendela;

/// <summary>Log lokal harian. Tidak pernah dikirim ke mana pun.</summary>
internal static class Log
{
    private static readonly Lock Gate = new();

    static Log()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(AppPaths.Logs, "djendela-*.log"))
                if (File.GetLastWriteTime(file) < DateTime.Now.AddDays(-14))
                    File.Delete(file);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static void Write(string source, string message)
    {
        var now = DateTime.Now;
        lock (Gate)
        {
            try
            {
                File.AppendAllText(Path.Combine(AppPaths.Logs, $"djendela-{now:yyyyMMdd}.log"),
                    $"{now:HH:mm:ss.fff} [{source}] {message}{Environment.NewLine}");
            }
            catch (IOException) { }                 // log gagal tidak boleh mengganggu aplikasi
            catch (UnauthorizedAccessException) { }
        }
    }
}
