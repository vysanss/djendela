using System.IO;

namespace Djendela;

/// <summary>
/// Semua data djendela disimpan lokal di %LOCALAPPDATA%\djendela.
/// Variabel DJENDELA_DATA bisa memindahkannya, dipakai untuk pengujian.
/// </summary>
internal static class AppPaths
{
    public static string? CustomData =>
        Environment.GetEnvironmentVariable("DJENDELA_DATA") is { Length: > 0 } path ? path : null;

    public static string Data { get; } = Directory.CreateDirectory(CustomData ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "djendela")).FullName;

    public static string Logs { get; } = Directory.CreateDirectory(Path.Combine(Data, "logs")).FullName;

    public static string Settings { get; } = Path.Combine(Data, "settings.json");
}
