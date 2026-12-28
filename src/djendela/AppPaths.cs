using System.IO;

namespace Djendela;

/// <summary>Semua data djendela disimpan lokal di %LOCALAPPDATA%\djendela.</summary>
internal static class AppPaths
{
    public static string Data { get; } = Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "djendela")).FullName;

    public static string Logs { get; } = Directory.CreateDirectory(Path.Combine(Data, "logs")).FullName;

    public static string Settings { get; } = Path.Combine(Data, "settings.json");
}
