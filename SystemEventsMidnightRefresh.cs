using Microsoft.Win32;

namespace CalendarTray;

public static class SystemEventsMidnightRefresh
{
    private static readonly object Gate = new();
    private static System.Threading.Timer? _timer;
    private static Action? _refresh;

    public static void Start(Action refresh)
    {
        lock (Gate)
        {
            _refresh = refresh;
            SystemEvents.TimeChanged += OnTimeChanged;
            ScheduleNextMidnight();
        }
    }

    public static void Stop()
    {
        lock (Gate)
        {
            SystemEvents.TimeChanged -= OnTimeChanged;
            _timer?.Dispose();
            _timer = null;
            _refresh = null;
        }
    }

    private static void OnTimeChanged(object? sender, EventArgs e)
    {
        _refresh?.Invoke();
        ScheduleNextMidnight();
    }

    private static void ScheduleNextMidnight()
    {
        var now = DateTime.Now;
        var next = now.Date.AddDays(1).AddSeconds(1);
        var due = next - now;

        _timer?.Dispose();
        _timer = new System.Threading.Timer(
            _ =>
            {
                _refresh?.Invoke();
                ScheduleNextMidnight();
            },
            null,
            due,
            Timeout.InfiniteTimeSpan);
    }
}
