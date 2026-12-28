using System.IO;

namespace Djendela.Engine;

/// <summary>
/// Mencari program mesin. Urutan: pilihan user, variabel lingkungan, folder di sebelah djendela.exe
/// (dipakai installer), lalu folder yang sama di %LOCALAPPDATA%\djendela.
/// </summary>
internal sealed record EngineLocator(string ExeName, string Folder, string Variable)
{
    public static EngineLocator UxPlay { get; } = new("uxplay.exe", "engine", "DJENDELA_ENGINE");
    public static EngineLocator Scrcpy { get; } = new("scrcpy.exe", "scrcpy", "DJENDELA_SCRCPY");

    public string? Find(string? userChoice)
    {
        string?[] candidates =
        [
            userChoice,
            Environment.GetEnvironmentVariable(Variable),
            Path.Combine(AppContext.BaseDirectory, Folder, ExeName),
            Path.Combine(AppPaths.Data, Folder, ExeName),
        ];
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }
}
