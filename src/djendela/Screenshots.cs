using System.IO;
using System.Windows.Media.Imaging;

namespace Djendela;

internal static class Screenshots
{
    // Folder Pictures diambil dari Windows, karena bisa saja dipindah ke OneDrive.
    public static string Folder { get; } = AppPaths.CustomData is { } data
        ? Path.Combine(data, "Pictures")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "djendela");

    /// <summary>Simpan sebagai PNG dan kembalikan lokasinya.</summary>
    public static string Save(BitmapSource image)
    {
        Directory.CreateDirectory(Folder);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        var path = Path.Combine(Folder, $"djendela {DateTime.Now:yyyy-MM-dd HH.mm.ss.fff}.png");
        using var file = new FileStream(path, FileMode.CreateNew);
        encoder.Save(file);
        return path;
    }
}
