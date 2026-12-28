using System.Text;

namespace Djendela;

/// <summary>Aturan nama yang tampil di daftar Screen Mirroring iPhone.</summary>
internal static class DeviceName
{
    public const string Default = "djendela";

    // Nama layanan mDNS maksimal 63 byte, dan UxPlay memakai 13 byte di depannya untuk alamat MAC.
    private const int MaxBytes = 50;

    /// <summary>Null kalau nama boleh dipakai, atau penjelasan masalahnya.</summary>
    public static string? Problem(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Namanya masih kosong.";
        if (name.StartsWith('-')) return "Nama nggak boleh diawali tanda minus (-).";
        if (name.Any(char.IsControl) || name.Contains('"')) return "Nama nggak boleh berisi tanda kutip ganda.";
        // mDNS Windows memotong nama di titik pertama.
        if (name.Contains('.')) return "Nama nggak boleh pakai titik.";
        if (Encoding.UTF8.GetByteCount(name) > MaxBytes) return "Namanya kepanjangan. Coba yang lebih pendek.";
        return null;
    }
}
