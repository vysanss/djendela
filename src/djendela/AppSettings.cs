using System.IO;
using System.Text.Json;

namespace Djendela;

internal sealed class AppSettings
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Lokasi uxplay.exe pilihan user. Kosong berarti dicari otomatis.</summary>
    public string? EnginePath { get; set; }

    /// <summary>Log mesin super detail untuk mencari masalah. Diisi manual di settings.json.</summary>
    public bool EngineDebug { get; set; }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.Settings))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.Settings)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Write("app", "Setelan tidak terbaca, pakai bawaan: " + ex.Message);
        }
        return new();
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(AppPaths.Settings, JsonSerializer.Serialize(this, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write("app", "Setelan gagal disimpan: " + ex.Message);
        }
    }
}
