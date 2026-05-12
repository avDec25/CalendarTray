using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WpfButton = System.Windows.Controls.Button;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfColor = System.Windows.Media.Color;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfVerticalAlignment = System.Windows.VerticalAlignment;

namespace CalendarTray;

public partial class CalendarFlyoutWindow : Window
{
    private readonly DayOfWeek _firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
    private CalendarMonth _previousMonth;
    private CalendarMonth _month;
    private CalendarMonth _nextMonth;

    public CalendarFlyoutWindow()
    {
        _month = new CalendarMonth(DateOnly.FromDateTime(DateTime.Today), _firstDayOfWeek);
        _previousMonth = _month.Previous();
        _nextMonth = _month.Next();

        InitializeComponent();
        MouseLeave += (_, _) => Hide();
        KeyDown += OnKeyDown;
        Render();
    }

    public void ShowNear()
    {
        Render();

        var placement = CalculatePlacement();
        Left = placement.Left;
        Top = placement.Top;
        Show();
    }

    private TaskbarPlacement CalculatePlacement()
    {
        var cursor = System.Windows.Forms.Cursor.Position;
        var area = System.Windows.Forms.Screen.FromPoint(cursor).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        var left = area.Left / dpi.DpiScaleX;
        var top = area.Top / dpi.DpiScaleY;
        var right = area.Right / dpi.DpiScaleX;
        var bottom = area.Bottom / dpi.DpiScaleY;
        const double flyoutWidth = 1040;
        const double flyoutHeight = 430;
        const double edgeGap = 8;

        return new TaskbarPlacement(
            Math.Max(left + edgeGap, right - flyoutWidth - edgeGap),
            Math.Max(top + edgeGap, bottom - flyoutHeight - edgeGap));
    }

    private void Render()
    {
        TodayText.Text = DateTime.Today.ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
        MonthTitle.Text = _month.Title;

        MonthsPanel.Children.Clear();
        MonthsPanel.Children.Add(CreateMonthPanel(_previousMonth, ComparisonMonth.Previous));
        MonthsPanel.Children.Add(CreateMonthPanel(_month, ComparisonMonth.Center));
        MonthsPanel.Children.Add(CreateMonthPanel(_nextMonth, ComparisonMonth.Next));
    }

    private FrameworkElement CreateMonthPanel(CalendarMonth month, ComparisonMonth comparisonMonth)
    {
        var isCenterMonth = comparisonMonth == ComparisonMonth.Center;
        var panel = new Grid
        {
            Width = 310,
            Margin = new Thickness(isCenterMonth ? 16 : 0, 0, isCenterMonth ? 16 : 0, 0)
        };

        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = CreateMonthHeader(month, comparisonMonth);
        Grid.SetRow(header, 0);
        panel.Children.Add(header);

        var weekdayGrid = new UniformGrid { Columns = 7 };
        Grid.SetRow(weekdayGrid, 2);
        foreach (var label in month.WeekdayLabels)
        {
            weekdayGrid.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = (WpfBrush)FindResource("SecondaryTextBrush"),
                HorizontalAlignment = WpfHorizontalAlignment.Center,
                VerticalAlignment = WpfVerticalAlignment.Center
            });
        }
        panel.Children.Add(weekdayGrid);

        var daysGrid = new UniformGrid
        {
            Columns = 7,
            Rows = 6
        };
        Grid.SetRow(daysGrid, 4);
        foreach (var day in month.Days)
        {
            daysGrid.Children.Add(CreateDayCell(day));
        }
        panel.Children.Add(daysGrid);

        return panel;
    }

    private FrameworkElement CreateMonthHeader(CalendarMonth month, ComparisonMonth comparisonMonth)
    {
        var header = new Grid { MinHeight = 32 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

        if (comparisonMonth == ComparisonMonth.Previous)
        {
            var previousButton = CreateMonthStepButton("<", PreviousComparisonMonth_Click);
            Grid.SetColumn(previousButton, 0);
            header.Children.Add(previousButton);
        }

        var title = new TextBlock
        {
            Text = month.Title,
            FontSize = comparisonMonth == ComparisonMonth.Center ? 18 : 16,
            FontWeight = comparisonMonth == ComparisonMonth.Center ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = (WpfBrush)FindResource("PrimaryTextBrush"),
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = WpfVerticalAlignment.Center
        };
        Grid.SetColumn(title, 1);
        header.Children.Add(title);

        if (comparisonMonth == ComparisonMonth.Next)
        {
            var nextButton = CreateMonthStepButton(">", NextComparisonMonth_Click);
            Grid.SetColumn(nextButton, 2);
            header.Children.Add(nextButton);
        }

        return header;
    }

    private WpfButton CreateMonthStepButton(string content, RoutedEventHandler clickHandler)
    {
        var button = new WpfButton
        {
            Width = 26,
            Height = 28,
            Content = content,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(0),
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = WpfVerticalAlignment.Center,
            Style = (Style)FindResource("CalendarIconButtonStyle")
        };

        button.Click += clickHandler;
        return button;
    }

    private FrameworkElement CreateDayCell(CalendarDay day)
    {
        var isHighlightedToday = day.IsToday && day.IsInCurrentMonth;
        var text = new TextBlock
        {
            Text = day.Date.Day.ToString(CultureInfo.CurrentCulture),
            FontSize = isHighlightedToday ? 15 : 13,
            FontWeight = isHighlightedToday ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = ResolveDayTextBrush(day, isHighlightedToday),
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = WpfVerticalAlignment.Center
        };

        if (isHighlightedToday)
        {
            return CreateTodayCell(text);
        }

        return new Border
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Background = WpfBrushes.Transparent,
            Child = text
        };
    }

    private static FrameworkElement CreateTodayCell(TextBlock text)
    {
        var cell = new Grid
        {
            Width = 46,
            Height = 46,
            Margin = new Thickness(-3),
            ClipToBounds = false
        };

        cell.Children.Add(new Border
        {
            Width = 44,
            Height = 44,
            BorderBrush = new SolidColorBrush(WpfColor.FromRgb(185, 28, 28)),
            BorderThickness = new Thickness(4),
            CornerRadius = new CornerRadius(22),
            Background = WpfBrushes.Transparent,
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = WpfVerticalAlignment.Center
        });

        cell.Children.Add(new Border
        {
            Width = 32,
            Height = 32,
            BorderBrush = new SolidColorBrush(WpfColor.FromRgb(185, 28, 28)),
            BorderThickness = new Thickness(3),
            CornerRadius = new CornerRadius(16),
            Background = WpfBrushes.Transparent,
            HorizontalAlignment = WpfHorizontalAlignment.Center,
            VerticalAlignment = WpfVerticalAlignment.Center
        });

        cell.Children.Add(text);
        return cell;
    }

    private WpfBrush ResolveDayTextBrush(CalendarDay day, bool isHighlightedToday)
    {
        if (isHighlightedToday)
        {
            return (WpfBrush)FindResource("PrimaryTextBrush");
        }

        return day.IsInCurrentMonth
            ? (WpfBrush)FindResource("PrimaryTextBrush")
            : (WpfBrush)FindResource("SecondaryTextBrush");
    }

    private void PreviousMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.Previous();
        SyncComparisonMonths();
        Render();
    }

    private void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.Next();
        SyncComparisonMonths();
        Render();
    }

    private void Today_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.Today();
        SyncComparisonMonths();
        Render();
    }

    private void PreviousComparisonMonth_Click(object sender, RoutedEventArgs e)
    {
        _previousMonth = _previousMonth.Previous();
        Render();
    }

    private void NextComparisonMonth_Click(object sender, RoutedEventArgs e)
    {
        _nextMonth = _nextMonth.Next();
        Render();
    }

    private void SyncComparisonMonths()
    {
        _previousMonth = _month.Previous();
        _nextMonth = _month.Next();
    }

    private void OnKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
        }
    }

    private enum ComparisonMonth
    {
        Previous,
        Center,
        Next
    }
}
