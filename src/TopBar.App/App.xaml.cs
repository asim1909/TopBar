using System.Globalization;
using System.Windows;
using TopBar.Core;
using TopBar.Infrastructure;
using TopBar.Services;
using TopBar.Widgets;

namespace TopBar.App;

public partial class App : Application
{
    private SingleInstance? _instance;
    private TrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            LocalLog.Error("dispatcher", args.Exception);
            Shutdown(1);
        };

        _instance = new SingleInstance();
        if (!_instance.IsFirst)
        {
            Shutdown();
            return;
        }

        var bar = new BarViewModel();
        var minutes = new MinuteClock(TimeProvider.System);
        var clock = new ClockViewModel(minutes.Now, CultureInfo.CurrentCulture);
        var window = new BarWindow(bar, minutes, clock);
        MainWindow = window;
        _tray = new TrayIcon(bar.Open, bar.Collapse, bar.Hide, window.Close, window.ShowPreferences);
        _tray.SetEnabled(window.ShowTray);
        window.TrayVisibility += _tray.SetEnabled;
        bar.PropertyChanged += (_, _) =>
            _tray.Update(bar.State != BarState.Hidden, bar.State == BarState.Expanded);
        _instance.Listen(() => Dispatcher.BeginInvoke(() =>
        {
            if (!Dispatcher.HasShutdownStarted)
            {
                bar.Open();
                window.Activate();
            }
        }));
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        _tray?.Dispose();
        base.OnExit(e);
    }
}
