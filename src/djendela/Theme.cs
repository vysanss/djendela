using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace Djendela;

internal enum ThemeChoice { Windows, Light, Dark }

/// <summary>Mode terang dan gelap untuk semua jendela djendela.</summary>
internal static partial class Theme
{
    private const int UseDarkTitleBar = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE

    private static ThemeChoice _choice;
    private static bool? _dark;

    /// <summary>Ikut berubah kalau mode Windows diganti selagi djendela terbuka.</summary>
    public static void FollowWindows() => SystemEvents.UserPreferenceChanged += (_, e) =>
    {
        if (e.Category == UserPreferenceCategory.General)
            Application.Current?.Dispatcher.BeginInvoke(() => Apply(_choice));
    };

    public static void Apply(ThemeChoice choice)
    {
        _choice = choice;
        var dark = choice == ThemeChoice.Dark || (choice == ThemeChoice.Windows && WindowsIsDark());
        if (dark == _dark) return;
        _dark = dark;
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative),
        };
        foreach (Window window in Application.Current.Windows) SetTitleBar(window);
    }

    /// <summary>Panggil sekali per jendela, supaya warna title bar-nya ikut sejak awal.</summary>
    public static void Attach(Window window) => window.SourceInitialized += (_, _) => SetTitleBar(window);

    private static void SetTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var dark = _dark == true ? 1 : 0;
        // Windows 10 lama tidak kenal opsi ini. Tidak apa-apa, title bar-nya tetap warna bawaan.
        if (handle != 0) _ = DwmSetWindowAttribute(handle, UseDarkTitleBar, in dark, sizeof(int));
    }

    private static bool WindowsIsDark() => Registry.GetValue(
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
        "AppsUseLightTheme", 1) is 0;

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);
}
