using System.Windows.Forms;

namespace CalendarTray;

public sealed class TrayIconHost : IDisposable
{
    private readonly CalendarFlyoutWindow _flyoutWindow;
    private readonly NotifyIcon _notifyIcon;
    private bool _disposed;

    public TrayIconHost(CalendarFlyoutWindow flyoutWindow)
    {
        _flyoutWindow = flyoutWindow;
        _notifyIcon = new NotifyIcon
        {
            Icon = TrayIconRenderer.Render(DateTime.Today),
            Text = "Calendar",
            Visible = true,
            ContextMenuStrip = BuildContextMenu()
        };

        _notifyIcon.MouseMove += (_, _) => StartHoverPreview();
        _notifyIcon.MouseClick += OnMouseClick;
        SystemEventsMidnightRefresh.Start(RefreshTrayIcon);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SystemEventsMidnightRefresh.Stop();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    private ContextMenuStrip BuildContextMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open calendar", null, (_, _) => ShowFlyout());
        menu.Items.Add("Today", null, (_, _) => ShowFlyout());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => System.Windows.Application.Current.Shutdown());
        return menu;
    }

    private void StartHoverPreview()
    {
        ShowFlyout();
    }

    private void OnMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ShowFlyout();
        }
    }

    private void ShowFlyout()
    {
        _flyoutWindow.ShowNear();
    }

    private void RefreshTrayIcon()
    {
        var oldIcon = _notifyIcon.Icon;
        _notifyIcon.Icon = TrayIconRenderer.Render(DateTime.Today);
        oldIcon?.Dispose();
    }

}
