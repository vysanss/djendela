using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Djendela;

internal sealed class AppSettings
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Jenis HP yang terakhir dipilih.</summary>
    public bool UseAndroid { get; set; }

    /// <summary>Alamat Wi-Fi HP Android yang pernah disambungkan, contoh 192.168.1.7:5555.</summary>
    public string? AndroidAddress { get; set; }

    /// <summary>HP Android bisa dikontrol pakai mouse.</summary>
    public bool ControlAndroid { get; set; } = true;

    /// <summary>Nama yang muncul di iPhone.</summary>
    public string DeviceName { get; set; } = Djendela.DeviceName.Default;

    /// <summary>Mode terang, gelap, atau ikut Windows.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ThemeChoice>))]
    public ThemeChoice Theme { get; set; }

    /// <summary>Jendela selalu di atas aplikasi lain.</summary>
    public bool AlwaysOnTop { get; set; }

    public double WindowWidth { get; set; } = 440;

    public double WindowHeight { get; set; } = 860;

    /// <summary>Lokasi uxplay.exe pilihan user. Kosong berarti dicari otomatis.</summary>
    public string? EnginePath { get; set; }

    /// <summary>Lokasi scrcpy.exe pilihan user. Kosong berarti dicari otomatis.</summary>
    public string? ScrcpyPath { get; set; }

    /// <summary>Log mesin super detail untuk mencari masalah. Diisi manual di settings.json.</summary>
    public bool EngineDebug { get; set; }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.Settings))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.Settings)) ?? new();
                // File bisa diedit manual, jadi isinya dicek lagi.
                if (settings.DeviceName is null || Djendela.DeviceName.Problem(settings.DeviceName) is not null)
                    settings.DeviceName = Djendela.DeviceName.Default;
                return settings;
            }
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
            // Tulis ke file sementara dulu, supaya setelan lama tidak rusak kalau prosesnya terputus.
            var temp = AppPaths.Settings + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, Options));
            File.Move(temp, AppPaths.Settings, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write("app", "Setelan gagal disimpan: " + ex.Message);
        }
    }
}
