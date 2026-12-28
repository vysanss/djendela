using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Djendela.Engine;
using Djendela.Mirroring;
using Microsoft.Win32;

namespace Djendela;

public partial class MainWindow : Window
{
    private enum State { Off, Waiting, Connected, Error }

    private readonly AppSettings _settings = AppSettings.Load();
    private MirrorSession? _session;
    private MirrorStatus? _status;
    private bool _videoVisible;
    private bool _fullscreen;
    private WindowState _stateBeforeFullscreen;
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.5) };

    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Clamp(_settings.WindowWidth, MinWidth, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(_settings.WindowHeight, MinHeight, SystemParameters.WorkArea.Height);
        Topmost = _settings.AlwaysOnTop;
        TopmostButton.IsChecked = Topmost;
        (_settings.UseAndroid ? AndroidOption : IPhoneOption).IsChecked = true;
        Video.VideoChanged += OnVideoChanged;
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            Toast.IsOpen = false;
        };
        ShowOff();
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        if (_session is null) StartSession();
        else
        {
            StopSession();
            ShowOff();
        }
    }

    private void StartSession()
    {
        MirrorSession session = _settings.UseAndroid ? new AndroidSession(_settings) : new IPhoneSession(_settings);
        _session = session;
        _status = null;
        session.EngineStarted += pid => Video.Watch(pid, session.Profile);
        session.EngineStopping += Video.Unwatch;
        session.Notice += ShowToast;
        session.StatusChanged += status =>
        {
            if (session != _session) return;
            _status = status;
            ShowRunning();
        };
        session.Failed += failure =>
        {
            if (session != _session) return;
            StopSession();
            Show(State.Error, failure.Title, failure.Body);
            PickEngineButton.Visibility = failure.EngineMissing ? Visibility.Visible : Visibility.Collapsed;
        };
        session.Start();
    }

    private void StopSession()
    {
        var session = _session;
        _session = null;
        session?.Dispose();
    }

    private void OnSourceChanged(object sender, RoutedEventArgs e)
    {
        var android = AndroidOption.IsChecked == true;
        if (!IsInitialized || android == _settings.UseAndroid) return;
        _settings.UseAndroid = android;
        _settings.Save();
        ShowOff();
    }

    private void OnWifi(object sender, RoutedEventArgs e) => (_session as AndroidSession)?.SwitchToWifi();

    private void OnVideoChanged(bool visible)
    {
        _videoVisible = visible;
        Video.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
        ScreenshotButton.IsEnabled = visible;
        ShowRunning();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.F11 when !e.IsRepeat:
                SetFullscreen(!_fullscreen);
                break;
            case Key.Escape when _fullscreen:
                SetFullscreen(false);
                break;
            case Key.F12 when !e.IsRepeat:
                TakeScreenshot();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void OnFullscreen(object sender, RoutedEventArgs e) => SetFullscreen(true);

    private void SetFullscreen(bool on)
    {
        if (on == _fullscreen) return;
        _fullscreen = on;
        ControlBar.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        if (on)
        {
            _stateBeforeFullscreen = WindowState;
            // Harus Normal dulu: jendela yang sudah maximize tidak akan menutupi taskbar.
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            ShowToast("Tekan Esc buat keluar dari layar penuh");
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = _stateBeforeFullscreen;
            Toast.IsOpen = false;
        }
    }

    private void OnTopmost(object sender, RoutedEventArgs e)
    {
        Topmost = TopmostButton.IsChecked == true;
        _settings.AlwaysOnTop = Topmost;
        _settings.Save();
    }

    private void OnScreenshot(object sender, RoutedEventArgs e) => TakeScreenshot();

    private async void TakeScreenshot()
    {
        if (!_videoVisible || !ScreenshotButton.IsEnabled) return;
        ScreenshotButton.IsEnabled = false;
        try
        {
            if (await Video.CaptureAsync() is not { } image)
            {
                ShowToast("Screenshot gagal. Coba sekali lagi, ya.");
                return;
            }
            var path = await Task.Run(() => Screenshots.Save(image));
            Log.Write("app", $"Screenshot {image.PixelWidth}x{image.PixelHeight}: {path}");
            ShowToast("Screenshot tersimpan di Pictures\\djendela");
        }
        catch (Exception ex)
        {
            Log.Write("app", "Screenshot gagal: " + ex);
            ShowToast("Screenshot gagal disimpan. Cek sisa ruang dan izin folder Pictures.");
        }
        finally
        {
            ScreenshotButton.IsEnabled = _videoVisible;
        }
    }

    private void ShowToast(string text)
    {
        ToastText.Text = text;
        Toast.IsOpen = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void OnRename(object sender, RoutedEventArgs e)
    {
        var dialog = new RenameWindow(_settings.DeviceName, willDisconnect: _session is not null) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.NewName == _settings.DeviceName) return;

        _settings.DeviceName = dialog.NewName;
        _settings.Save();
        Log.Write("app", "Nama perangkat diganti");

        // Nama hanya dibaca mesin saat mulai. Status dicek lagi karena mesin bisa saja mati selama dialog terbuka.
        if (_session is null) return;
        StopSession();
        StartSession();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        var size = RestoreBounds;
        if (size.IsEmpty) return;
        _settings.WindowWidth = size.Width;
        _settings.WindowHeight = size.Height;
        _settings.Save();
    }

    private void OnPickEngine(object sender, RoutedEventArgs e)
    {
        var engine = _settings.UseAndroid ? EngineLocator.Scrcpy : EngineLocator.UxPlay;
        var dialog = new OpenFileDialog
        {
            Title = "Pilih " + engine.ExeName,
            Filter = "Mesin djendela|" + engine.ExeName,
        };
        if (dialog.ShowDialog(this) != true) return;
        if (_settings.UseAndroid) _settings.ScrcpyPath = dialog.FileName;
        else _settings.EnginePath = dialog.FileName;
        _settings.Save();
        ShowOff();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        StopSession();
        Log.Write("app", "djendela ditutup");
    }

    private void ShowOff() => Show(State.Off, "layar HP-mu, di PC-mu", _settings.UseAndroid
        ? "Klik Mulai, lalu colok HP pakai kabel USB.\n\n"
          + "Pertama kali pakai? Nyalakan USB debugging dulu di HP:\n"
          + "1. Settings > About phone, ketuk Build number 7 kali\n"
          + "2. Settings > Developer options, nyalakan USB debugging\n"
          + "Letak menunya bisa sedikit beda tiap merek."
        : "Klik Mulai, lalu sambungkan iPhone-mu.");

    private void ShowRunning()
    {
        if (_session is null || _status is not { } status) return;
        if (_videoVisible) Show(State.Connected, "", "");
        else Show(status.State == MirrorState.Connected ? State.Connected : State.Waiting, status.Title, status.Body);
    }

    private void Show(State state, string title, string body)
    {
        var android = _settings.UseAndroid;
        var (label, color) = state switch
        {
            State.Waiting => (android ? "Menunggu Android" : "Menunggu iPhone", Colors.Goldenrod),
            State.Connected => (_status?.DeviceName is { } name ? $"Tersambung ke {name}" : "Tersambung",
                Colors.MediumSeaGreen),
            State.Error => ("Ada masalah", Colors.IndianRed),
            _ => ("Mati", Colors.Gray),
        };
        StatusText.Text = label;
        StatusText.ToolTip = label;
        StatusDot.Fill = new SolidColorBrush(color);
        MessageTitle.Text = title;
        MessageBody.Text = body;
        PickEngineButton.Visibility = Visibility.Collapsed;

        var running = _session is not null;
        ToggleButton.Content = running ? "Berhenti" : "Mulai";
        // Jenis HP cuma bisa diganti saat mirroring mati.
        SourcePanel.Visibility = running ? Visibility.Collapsed : Visibility.Visible;
        RenameButton.Visibility = android ? Visibility.Collapsed : Visibility.Visible;
        WifiButton.Visibility = android ? Visibility.Visible : Visibility.Collapsed;
        WifiButton.IsEnabled = state == State.Connected && (_session as AndroidSession)?.Current is { IsWifi: false };
    }
}
