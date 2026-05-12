namespace CalendarTray;

public sealed record CalendarDay(DateOnly Date, bool IsInCurrentMonth, bool IsToday);
