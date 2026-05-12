using System.Windows;
using WpfApplication = System.Windows.Application;

namespace CalendarTray;

public partial class App : WpfApplication
{
    private TrayIconHost? _trayIconHost;
    private CalendarFlyoutWindow? _flyoutWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _flyoutWindow = new CalendarFlyoutWindow();
        _trayIconHost = new TrayIconHost(_flyoutWindow);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIconHost?.Dispose();
        base.OnExit(e);
    }
}
