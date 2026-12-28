using System.IO;

namespace Djendela.Engine;

/// <summary>
/// Mencari uxplay.exe. Urutan: pilihan user, variabel DJENDELA_ENGINE,
/// folder "engine" di sebelah djendela.exe (dipakai installer), lalu %LOCALAPPDATA%\djendela\engine.
/// </summary>
internal static class EngineLocator
{
    public const string ExeName = "uxplay.exe";

    public static string? Find(AppSettings settings)
    {
        string?[] candidates =
        [
            settings.EnginePath,
            Environment.GetEnvironmentVariable("DJENDELA_ENGINE"),
            Path.Combine(AppContext.BaseDirectory, "engine", ExeName),
            Path.Combine(AppPaths.Data, "engine", ExeName),
        ];
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }
}
