using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Djendela.Video;

/// <summary>Mengambil isi satu jendela, tanpa ikut mengambil jendela lain yang menutupinya.</summary>
internal static partial class WindowCapture
{
    private const uint ClientOnly = 1, RenderFullContent = 2;

    public static unsafe BitmapSource? Capture(nint hwnd)
    {
        if (!GetClientRect(hwnd, out var rect) || rect.Right <= 0 || rect.Bottom <= 0) return null;

        var header = new BitmapInfoHeader
        {
            Size = (uint)sizeof(BitmapInfoHeader),
            Width = rect.Right,
            Height = -rect.Bottom, // negatif: baris pertama ada di atas
            Planes = 1,
            BitCount = 32,
        };
        var dc = CreateCompatibleDC(0);
        var bitmap = CreateDIBSection(dc, &header, 0, out var bits, 0, 0);
        if (bitmap == 0)
        {
            DeleteDC(dc);
            return null;
        }
        var previous = SelectObject(dc, bitmap);
        try
        {
            if (!PrintWindow(hwnd, dc, ClientOnly | RenderFullContent)) return null;
            GdiFlush();
            var stride = rect.Right * 4;
            var image = BitmapSource.Create(rect.Right, rect.Bottom, 96, 96, PixelFormats.Bgr32, null,
                bits, stride * rect.Bottom, stride);
            image.Freeze();
            return image;
        }
        finally
        {
            SelectObject(dc, previous);
            DeleteObject(bitmap);
            DeleteDC(dc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, SizeImage;
        public int XPelsPerMeter, YPelsPerMeter;
        public uint ClrUsed, ClrImportant;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetClientRect(nint hwnd, out NativeRect rect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PrintWindow(nint hwnd, nint dc, uint flags);

    [LibraryImport("gdi32.dll")] private static partial nint CreateCompatibleDC(nint dc);
    [LibraryImport("gdi32.dll")] private static unsafe partial nint CreateDIBSection(nint dc, BitmapInfoHeader* info, uint usage, out nint bits, nint section, uint offset);
    [LibraryImport("gdi32.dll")] private static partial nint SelectObject(nint dc, nint obj);
    [LibraryImport("gdi32.dll")] private static partial int DeleteObject(nint obj);
    [LibraryImport("gdi32.dll")] private static partial int DeleteDC(nint dc);
    [LibraryImport("gdi32.dll")] private static partial int GdiFlush();
}
