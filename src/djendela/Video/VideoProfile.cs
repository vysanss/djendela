namespace Djendela.Video;

/// <summary>Ciri jendela video sebuah mesin.</summary>
/// <param name="WindowClass">Awalan nama kelas jendelanya.</param>
/// <param name="FrameWidth">Lebar area yang pasti memuat video ukuran asli.</param>
/// <param name="FrameHeight">Tinggi area yang pasti memuat video ukuran asli.</param>
/// <param name="BarColor">Warna pinggiran kalau mesinnya bisa diatur (0xRRGGBB). Null berarti hitam biasa.</param>
internal sealed record VideoProfile(string WindowClass, int FrameWidth, int FrameHeight, uint? BarColor);
