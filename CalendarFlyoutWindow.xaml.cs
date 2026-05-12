using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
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
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly IReadOnlyList<WorldClockOption> _worldClockOptions = BuildWorldClockOptions();
    private ICollectionView? _worldClockView;
    private WorldClockOption? _selectedWorldClock;
    private string _worldClockSearchText = string.Empty;

    public CalendarFlyoutWindow()
    {
        _month = new CalendarMonth(DateOnly.FromDateTime(DateTime.Today), _firstDayOfWeek);
        _previousMonth = _month.Previous();
        _nextMonth = _month.Next();

        InitializeComponent();
        _worldClockView = CollectionViewSource.GetDefaultView(_worldClockOptions);
        _worldClockView.Filter = FilterWorldClockOption;
        WorldClockPicker.ItemsSource = _worldClockView;
        WorldClockPicker.SelectedItem = _worldClockOptions.FirstOrDefault(option => option.TimeZoneId == "UTC")
            ?? _worldClockOptions.FirstOrDefault();
        MouseLeave += (_, _) => Hide();
        KeyDown += OnKeyDown;
        _clockTimer.Tick += (_, _) => UpdateClock(animate: true);
        _clockTimer.Start();
        UpdateClock(animate: false);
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
        MonthsPanel.Children.Clear();
        MonthsPanel.Children.Add(CreateMonthPanel(_previousMonth, ComparisonMonth.Previous));
        MonthsPanel.Children.Add(CreateMonthPanel(_month, ComparisonMonth.Center));
        MonthsPanel.Children.Add(CreateMonthPanel(_nextMonth, ComparisonMonth.Next));
    }

    private void UpdateClock(bool animate)
    {
        var now = DateTime.Now;
        LocalTimeZoneText.Text = FormatTimeZoneLabel(TimeZoneInfo.Local);
        HeaderTimeText.Text = now.ToString("hh:mm:ss tt", CultureInfo.CurrentCulture);
        HeaderDateText.Text = now.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);
        UpdateWorldClock(now);

        if (!animate)
        {
            return;
        }

        HeaderTimeText.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0.45, 1, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        WorldClockTimeText.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0.45, 1, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
    }

    private void UpdateWorldClock(DateTime localNow)
    {
        if (_selectedWorldClock is null)
        {
            WorldClockZoneText.Text = string.Empty;
            WorldClockTimeText.Text = string.Empty;
            WorldClockDateText.Text = string.Empty;
            return;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_selectedWorldClock.TimeZoneId);
        var worldNow = TimeZoneInfo.ConvertTime(localNow, timeZone);
        WorldClockTimeText.Text = worldNow.ToString("hh:mm:ss tt", CultureInfo.CurrentCulture);
        WorldClockZoneText.Text = _selectedWorldClock.Abbreviation;
        WorldClockDateText.Text = worldNow.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);
    }

    private static string FormatTimeZoneLabel(TimeZoneInfo timeZone)
    {
        var option = BuildWorldClockOptions()
            .FirstOrDefault(candidate => candidate.TimeZoneId == timeZone.Id);

        return option?.Abbreviation ?? GetFallbackTimeZoneAbbreviation(timeZone);
    }

    private static string GetFallbackTimeZoneAbbreviation(TimeZoneInfo timeZone)
    {
        if (timeZone.Id == "UTC")
        {
            return "UTC";
        }

        var words = timeZone.StandardName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => char.IsLetter(word[0]));

        var abbreviation = string.Concat(words.Select(word => char.ToUpperInvariant(word[0])));
        return string.IsNullOrWhiteSpace(abbreviation) ? timeZone.Id : abbreviation;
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

        var previousButton = CreateMonthStepButton("<", GetMonthStepHandler(comparisonMonth, step: -1));
        Grid.SetColumn(previousButton, 0);
        header.Children.Add(previousButton);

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

        var nextButton = CreateMonthStepButton(">", GetMonthStepHandler(comparisonMonth, step: 1));
        Grid.SetColumn(nextButton, 2);
        header.Children.Add(nextButton);

        return header;
    }

    private RoutedEventHandler GetMonthStepHandler(ComparisonMonth comparisonMonth, int step)
    {
        return comparisonMonth switch
        {
            ComparisonMonth.Previous when step < 0 => PreviousComparisonMonth_Click,
            ComparisonMonth.Previous => NextPreviousComparisonMonth_Click,
            ComparisonMonth.Center when step < 0 => PreviousCenterMonth_Click,
            ComparisonMonth.Center => NextCenterMonth_Click,
            ComparisonMonth.Next when step < 0 => PreviousNextComparisonMonth_Click,
            _ => NextComparisonMonth_Click
        };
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

    private void NextPreviousComparisonMonth_Click(object sender, RoutedEventArgs e)
    {
        _previousMonth = _previousMonth.Next();
        Render();
    }

    private void PreviousCenterMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.Previous();
        Render();
    }

    private void NextCenterMonth_Click(object sender, RoutedEventArgs e)
    {
        _month = _month.Next();
        Render();
    }

    private void PreviousNextComparisonMonth_Click(object sender, RoutedEventArgs e)
    {
        _nextMonth = _nextMonth.Previous();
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

    private void WorldClockPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedWorldClock = WorldClockPicker.SelectedItem as WorldClockOption;
        if (_selectedWorldClock is not null)
        {
            _worldClockSearchText = string.Empty;
            _worldClockView?.Refresh();
            HideWorldClockPicker();
        }

        UpdateClock(animate: false);
    }

    private void WorldClockDisplay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        ShowWorldClockPicker();
    }

    private void WorldClockPicker_DropDownClosed(object? sender, EventArgs e)
    {
        if (!WorldClockPicker.IsKeyboardFocusWithin)
        {
            HideWorldClockPicker();
        }
    }

    private void WorldClockPicker_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        WorldClockPicker.IsDropDownOpen = true;
    }

    private void WorldClockPicker_KeyUp(object sender, WpfKeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape or Key.Up or Key.Down)
        {
            return;
        }

        _worldClockSearchText = WorldClockPicker.Text.Trim();
        _worldClockView?.Refresh();
        WorldClockPicker.IsDropDownOpen = true;
    }

    private void ShowWorldClockPicker()
    {
        WorldClockPicker.Visibility = Visibility.Visible;
        WorldClockPicker.Focus();
        WorldClockPicker.IsDropDownOpen = true;
    }

    private void HideWorldClockPicker()
    {
        WorldClockPicker.IsDropDownOpen = false;
        WorldClockPicker.Visibility = Visibility.Collapsed;
    }

    private bool FilterWorldClockOption(object item)
    {
        if (item is not WorldClockOption option || string.IsNullOrWhiteSpace(_worldClockSearchText))
        {
            return true;
        }

        return option.DisplayText.Contains(_worldClockSearchText, StringComparison.CurrentCultureIgnoreCase)
            || option.SearchText.Contains(_worldClockSearchText, StringComparison.CurrentCultureIgnoreCase);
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

    private sealed record WorldClockOption(string Flag, string Country, string TimeZoneId)
    {
        public string DisplayText => $"{Flag} {Country} • {TimeZoneId}";

        public string SearchText => $"{Country} {TimeZoneId}";

        public string Abbreviation => TimeZoneId switch
        {
            "UTC" => "UTC",
            "India Standard Time" => "IST",
            "Eastern Standard Time" => "EST",
            "Central Standard Time" => "CST",
            "Mountain Standard Time" => "MST",
            "Pacific Standard Time" => "PST",
            "GMT Standard Time" => "GMT",
            "W. Europe Standard Time" => "CET",
            "Romance Standard Time" => "CET",
            "Arabian Standard Time" => "GST",
            "Singapore Standard Time" => "SGT",
            "China Standard Time" => "CST",
            "Tokyo Standard Time" => "JST",
            "AUS Eastern Standard Time" => "AEST",
            "New Zealand Standard Time" => "NZST",
            "E. South America Standard Time" => "BRT",
            "South Africa Standard Time" => "SAST",
            _ => TimeZoneId
        };
    }

    private static IReadOnlyList<WorldClockOption> BuildWorldClockOptions()
    {
        var options = new[]
        {
            new WorldClockOption("🌐", "UTC", "UTC"),
            new WorldClockOption("🇮🇳", "India", "India Standard Time"),
            new WorldClockOption("🇺🇸", "United States Eastern", "Eastern Standard Time"),
            new WorldClockOption("🇺🇸", "United States Central", "Central Standard Time"),
            new WorldClockOption("🇺🇸", "United States Mountain", "Mountain Standard Time"),
            new WorldClockOption("🇺🇸", "United States Pacific", "Pacific Standard Time"),
            new WorldClockOption("🇬🇧", "United Kingdom", "GMT Standard Time"),
            new WorldClockOption("🇩🇪", "Germany", "W. Europe Standard Time"),
            new WorldClockOption("🇫🇷", "France", "Romance Standard Time"),
            new WorldClockOption("🇦🇪", "United Arab Emirates", "Arabian Standard Time"),
            new WorldClockOption("🇸🇬", "Singapore", "Singapore Standard Time"),
            new WorldClockOption("🇨🇳", "China", "China Standard Time"),
            new WorldClockOption("🇯🇵", "Japan", "Tokyo Standard Time"),
            new WorldClockOption("🇦🇺", "Australia Eastern", "AUS Eastern Standard Time"),
            new WorldClockOption("🇳🇿", "New Zealand", "New Zealand Standard Time"),
            new WorldClockOption("🇧🇷", "Brazil", "E. South America Standard Time"),
            new WorldClockOption("🇿🇦", "South Africa", "South Africa Standard Time")
        };

        return options
            .Where(option => TimeZoneInfo.TryFindSystemTimeZoneById(option.TimeZoneId, out _))
            .OrderBy(option => option.Country, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }
}
