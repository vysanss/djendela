using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using Djendela.Engine;
using Microsoft.Win32;

namespace Djendela;

public partial class MainWindow : Window
{
    private enum State { Off, Waiting, Connected, Error }

    private readonly AppSettings _settings = AppSettings.Load();
    private readonly ConnectionTracker _connection = new();
    private EngineProcess? _engine;
    private bool _videoVisible;
    private string? _lastEngineError;

    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Clamp(_settings.WindowWidth, MinWidth, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(_settings.WindowHeight, MinHeight, SystemParameters.WorkArea.Height);
        Video.VideoChanged += OnVideoChanged;
        ShowOff();
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        if (_engine is null) StartEngine();
        else
        {
            StopEngine();
            ShowOff();
        }
    }

    private void StartEngine()
    {
        var path = EngineLocator.Find(_settings);
        if (path is null)
        {
            Show(State.Error, "Mesin nggak ketemu",
                "File uxplay.exe nggak ada di tempat biasanya. Pilih lokasinya lewat tombol di bawah, lalu klik Mulai.");
            PickEngineButton.Visibility = Visibility.Visible;
            return;
        }

        if (IsRunning("uxplay-windows"))
        {
            Show(State.Error, "uxplay-windows lagi jalan",
                "Supaya nggak bentrok, tutup dulu: klik kanan ikonnya di pojok kanan bawah taskbar, pilih keluar. Habis itu klik Mulai lagi.");
            return;
        }

        _lastEngineError = null;
        EngineProcess? engine = null;
        try
        {
            engine = new EngineProcess(path, _settings.DeviceName, _settings.EngineDebug);
            var current = engine;
            engine.Output += line => Dispatcher.BeginInvoke(() => OnEngineOutput(current, line));
            engine.ExitedUnexpectedly += code => Dispatcher.BeginInvoke(() => OnEngineExited(current, code));
            engine.Start();
        }
        catch (Exception ex)
        {
            Log.Write("app", "Mesin gagal dijalankan: " + ex);
            engine?.Dispose();
            Show(State.Error, "Mesin gagal dijalankan", ex.Message);
            return;
        }

        _engine = engine;
        _connection.Reset();
        Video.Watch(engine.Id);
        ShowRunning();
    }

    private void StopEngine()
    {
        Video.Unwatch();
        var engine = _engine;
        _engine = null;
        engine?.Dispose();
        _connection.Reset();
    }

    private void OnEngineOutput(EngineProcess engine, string line)
    {
        if (engine != _engine) return;
        var before = (_connection.ClientName, _connection.HasAudio);
        _connection.Read(line);
        if (before != (_connection.ClientName, _connection.HasAudio)) ShowRunning();

        if (line.Contains("No DNS-SD Server found") || line.Contains("dnssd_register") || line.Contains("dnssd library"))
            _lastEngineError = "Layanan Bonjour kayaknya lagi mati, jadi iPhone nggak bisa nemu PC ini. "
                + "Buka aplikasi Services di Windows, cari \"Bonjour Service\", lalu klik Start.";
    }

    private void OnEngineExited(EngineProcess engine, int code)
    {
        if (engine != _engine) return;
        Log.Write("app", "Mesin berhenti sendiri, kode " + code);
        StopEngine();
        Show(State.Error, "Mesin berhenti sendiri",
            _lastEngineError ?? $"Klik Mulai buat coba lagi. Kalau terus begini, cek log di {AppPaths.Logs}");
    }

    private void OnVideoChanged(bool visible)
    {
        _videoVisible = visible;
        Video.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
        if (_engine is not null) ShowRunning();
    }

    private void OnRename(object sender, RoutedEventArgs e)
    {
        var dialog = new RenameWindow(_settings.DeviceName, willDisconnect: _engine is not null) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.NewName == _settings.DeviceName) return;

        _settings.DeviceName = dialog.NewName;
        _settings.Save();
        Log.Write("app", "Nama perangkat diganti");

        // Nama hanya dibaca mesin saat mulai. Status dicek lagi karena mesin bisa saja mati selama dialog terbuka.
        if (_engine is null) return;
        StopEngine();
        StartEngine();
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
        var dialog = new OpenFileDialog
        {
            Title = "Pilih uxplay.exe",
            Filter = "Mesin UxPlay|" + EngineLocator.ExeName,
        };
        if (dialog.ShowDialog(this) != true) return;
        _settings.EnginePath = dialog.FileName;
        _settings.Save();
        ShowOff();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        StopEngine();
        Log.Write("app", "djendela ditutup");
    }

    private void ShowOff() => Show(State.Off, "layar HP-mu, di PC-mu", "Klik Mulai, lalu sambungkan iPhone-mu.");

    /// <summary>Tampilkan status selama mesin jalan: menunggu, tersambung, atau suara saja.</summary>
    private void ShowRunning()
    {
        if (_videoVisible)
            Show(State.Connected, "", "");
        else if (_connection.HasAudio)
            Show(State.Connected, "Suara iPhone diputar di PC",
                "Buat nampilin layarnya juga, buka Control Center di iPhone lalu ketuk Screen Mirroring.");
        else
            Show(State.Waiting, "Menunggu iPhone",
                $"Di iPhone, buka Control Center, ketuk Screen Mirroring, lalu pilih \"{_settings.DeviceName}\".\n"
                + "Pastikan iPhone dan PC ada di jaringan yang sama. Kalau Windows minta izin Firewall, klik Allow.");
    }

    private void Show(State state, string title, string body)
    {
        var (label, color) = state switch
        {
            State.Waiting => ("Menunggu iPhone", Colors.Goldenrod),
            State.Connected => (_connection.ClientName is { } name ? $"Tersambung ke {name}" : "Tersambung",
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
        ToggleButton.Content = _engine is null ? "Mulai" : "Berhenti";
    }

    private static bool IsRunning(string processName)
    {
        var found = Process.GetProcessesByName(processName);
        foreach (var process in found) process.Dispose();
        return found.Length > 0;
    }
}
