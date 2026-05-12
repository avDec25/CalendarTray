using System.Globalization;

namespace CalendarTray;

public sealed class CalendarMonth
{
    public CalendarMonth(DateOnly visibleMonth, DayOfWeek firstDayOfWeek)
    {
        VisibleMonth = new DateOnly(visibleMonth.Year, visibleMonth.Month, 1);
        FirstDayOfWeek = firstDayOfWeek;
        Days = BuildDays();
    }

    public DateOnly VisibleMonth { get; }

    public DayOfWeek FirstDayOfWeek { get; }

    public IReadOnlyList<CalendarDay> Days { get; }

    public string Title => VisibleMonth.ToString("MMMM yyyy", CultureInfo.CurrentCulture);

    public string[] WeekdayLabels
    {
        get
        {
            var labels = new string[7];
            var format = CultureInfo.CurrentCulture.DateTimeFormat;

            for (var index = 0; index < labels.Length; index++)
            {
                var day = (DayOfWeek)(((int)FirstDayOfWeek + index) % 7);
                labels[index] = format.AbbreviatedDayNames[(int)day];
            }

            return labels;
        }
    }

    public CalendarMonth Previous() => new(VisibleMonth.AddMonths(-1), FirstDayOfWeek);

    public CalendarMonth Next() => new(VisibleMonth.AddMonths(1), FirstDayOfWeek);

    public CalendarMonth Today() => new(DateOnly.FromDateTime(DateTime.Today), FirstDayOfWeek);

    private IReadOnlyList<CalendarDay> BuildDays()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var startOffset = ((int)VisibleMonth.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        var gridStart = VisibleMonth.AddDays(-startOffset);

        return Enumerable.Range(0, 42)
            .Select(offset =>
            {
                var date = gridStart.AddDays(offset);
                return new CalendarDay(
                    date,
                    date.Month == VisibleMonth.Month && date.Year == VisibleMonth.Year,
                    date == today);
            })
            .ToArray();
    }
}
