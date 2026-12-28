using System.Windows;

namespace Djendela;

public partial class App : Application
{
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstance = new Mutex(true, @"Local\djendela-single-instance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("djendela sudah terbuka. Cek di taskbar, ya.", "djendela",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) => Log.Write("app", "ERROR tak terduga: " + args.Exception);
        Log.Write("app", "djendela dibuka");
        base.OnStartup(e);
    }
}
