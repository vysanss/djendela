using System.Windows;
using System.Windows.Media.Imaging;

namespace Djendela.Video;

/// <summary>Membuang pinggiran hitam di sekitar gambar video.</summary>
internal static class FrameCrop
{
    // Rasio sisi pendek : sisi panjang layar iPhone dan iPad.
    private static readonly double[] ScreenRatios = [0.4615, 0.5625, 0.6567, 0.697, 0.75];

    /// <summary>
    /// Pilih bentuk layar terkecil yang memuat semua piksel tidak hitam. Dicocokkan ke bentuk layar,
    /// bukan asal potong bagian hitam, supaya tampilan mode gelap tidak ikut terpotong.
    /// </summary>
    /// <param name="barColor">Kalau warnanya khusus, pinggiran bisa dipotong persis tanpa menebak bentuk layar.</param>
    public static BitmapSource RemoveBars(BitmapSource frame, uint? barColor)
    {
        int width = frame.PixelWidth, height = frame.PixelHeight;
        var pixels = new uint[width * height];
        frame.CopyPixels(pixels, width * 4, 0);

        // Jarak terjauh isi gambar dari tengah, ke arah mendatar dan tegak.
        int left = width, right = -1, top = height, bottom = -1;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if ((pixels[y * width + x] & 0xFFFFFF) == (barColor ?? 0)) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        if (right < 0) return frame; // layar hitam semua

        if (barColor is not null) return Crop(frame, new(left, top, right - left + 1, bottom - top + 1));

        const int tolerance = 3;
        var best = new Int32Rect(0, 0, width, height);
        foreach (var ratio in ScreenRatios.SelectMany(r => new[] { r, 1 / r }))
        {
            var scale = Math.Min(width / ratio, height);
            int w = Math.Min(width, (int)Math.Round(scale * ratio)), h = Math.Min(height, (int)Math.Round(scale));
            var box = new Int32Rect((width - w) / 2, (height - h) / 2, w, h);
            var fits = left >= box.X - tolerance && right < box.X + w + tolerance
                && top >= box.Y - tolerance && bottom < box.Y + h + tolerance;
            if (fits && (long)w * h < (long)best.Width * best.Height) best = box;
        }
        return Crop(frame, best);
    }

    private static CroppedBitmap Crop(BitmapSource frame, Int32Rect area)
    {
        var cropped = new CroppedBitmap(frame, area);
        cropped.Freeze();
        return cropped;
    }
}
