using System.Globalization;
using MouseOdometer.Core;

namespace MouseOdometer.App;

/// <summary>The stats window: distance totals and leaderboards, pages scrolled, the cursor heatmap and the road trip.</summary>
internal sealed class StatsForm : Form
{
    private const int ChartDays = 14;
    private const int LeaderboardSize = 10;

    private readonly MouseTracker _tracker;
    private readonly Odometer _odometer;
    private readonly Func<IReadOnlyList<PixelRect>> _monitors;
    private readonly Func<DistanceUnit> _unit;
    private readonly DayOfWeek _firstDayOfWeek;
    private readonly Label _today = ValueLabel();
    private readonly Label _week = ValueLabel();
    private readonly Label _best = ValueLabel();
    private readonly Label _total = ValueLabel();
    private readonly Label _blurb = new() { AutoSize = true, Margin = new Padding(8, 4, 8, 4) };
    private readonly DailyBarChart _chart = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };
    private readonly ListView _topDays = Leaderboard("Day");
    private readonly ListView _topWeeks = Leaderboard("Week starting");
    private readonly Label _scrollToday = ValueLabel();
    private readonly Label _scrollWeek = ValueLabel();
    private readonly Label _scrollBest = ValueLabel();
    private readonly Label _scrollTotal = ValueLabel();
    private readonly Label _scrollBlurb = new() { AutoSize = true, Margin = new Padding(8, 4, 8, 4) };
    private readonly DailyBarChart _scrollChart = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };
    private readonly Label _heatmapBlurb = new() { AutoSize = true, Margin = new Padding(8, 8, 8, 4) };
    private readonly HeatmapControl _heatmap = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };
    private readonly Func<TripState> _trip;
    private readonly Action<Route> _startRoute;
    private readonly Label _tripTitle = new() { AutoSize = true, Margin = new Padding(8, 8, 8, 2) };
    private readonly Label _tripStatus = new() { AutoSize = true, Margin = new Padding(8, 2, 8, 4) };
    private readonly ProgressBar _tripBar = new() { Dock = DockStyle.Fill, Maximum = 1000, Height = 14, Margin = new Padding(8, 2, 8, 6) };
    private readonly RouteMapControl _map = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };
    private readonly ListView _milestones = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        Margin = new Padding(8, 2, 8, 8),
    };
    private readonly ComboBox _routePicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, Margin = new Padding(8, 6, 4, 4) };
    private readonly System.Windows.Forms.Timer _refresh = new() { Interval = 1000 };
    private (long Revision, DistanceUnit Unit, DateOnly Today, bool Paused, TripState Trip)? _shown;
    private (long Revision, DateOnly Today, bool Paused)? _scrollShown;
    private (long Revision, bool Paused, string Monitors)? _heatmapShown;
    private (TripState Trip, int Reached, DistanceUnit Unit)? _milestonesShown;
    private (TripState Trip, DistanceUnit Unit)? _pickerShown;
    private Font? _bold;

    public StatsForm(
        MouseTracker tracker, Func<IReadOnlyList<PixelRect>> monitors, Func<DistanceUnit> unit, DayOfWeek firstDayOfWeek, Icon icon,
        Func<TripState> trip, Action<Route> startRoute)
    {
        _tracker = tracker;
        _odometer = tracker.Odometer;
        _monitors = monitors;
        _trip = trip;
        _startRoute = startRoute;
        _unit = unit;
        _firstDayOfWeek = firstDayOfWeek;

        Text = "Mouse Odometer";
        Icon = icon;
        Font = SystemFonts.MessageBoxFont ?? Font;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(660, 660);
        MinimumSize = new Size(520, 520);

        var tiles = Tiles(_today, _week, _best, _total);

        var boards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        boards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        boards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        boards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        boards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        boards.Controls.Add(Caption("Top days"), 0, 0);
        boards.Controls.Add(Caption("Top weeks"), 1, 0);
        boards.Controls.Add(_topDays, 0, 1);
        boards.Controls.Add(_topWeeks, 1, 1);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        root.Controls.Add(tiles, 0, 0);
        root.Controls.Add(_blurb, 0, 1);
        root.Controls.Add(Caption($"Last {ChartDays} days"), 0, 2);
        root.Controls.Add(_chart, 0, 3);
        root.Controls.Add(boards, 0, 4);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var statsPage = new TabPage("Stats") { UseVisualStyleBackColor = true };
        statsPage.Controls.Add(root);
        var tripPage = new TabPage("Road trip") { UseVisualStyleBackColor = true };
        tripPage.Controls.Add(BuildTripPanel());
        tabs.TabPages.Add(statsPage);
        var scrollPage = new TabPage("Scrolling") { UseVisualStyleBackColor = true };
        scrollPage.Controls.Add(BuildScrollPanel());
        var heatmapPage = new TabPage("Heatmap") { UseVisualStyleBackColor = true };
        heatmapPage.Controls.Add(BuildHeatmapPanel());
        tabs.TabPages.Add(scrollPage);
        tabs.TabPages.Add(heatmapPage);
        tabs.TabPages.Add(tripPage);
        Controls.Add(tabs);

        _refresh.Tick += (_, _) => RefreshStats();
        Shown += (_, _) => { RefreshStats(); _refresh.Start(); };
        VisibleChanged += (_, _) => _refresh.Enabled = Visible;
    }

    public void RefreshStats()
    {
        RefreshDistance();
        RefreshScrolling();
        RefreshHeatmap();
    }

    private void RefreshDistance()
    {
        var unit = _unit();
        var log = _odometer.Log;
        var today = _odometer.Today;
        var state = (log.Revision, unit, today, _odometer.Paused, _trip());
        if (_shown == state)
        {
            return; // nothing changed since the last refresh
        }

        _shown = state;
        string Fmt(double m) => DistanceFormatter.Format(m, unit);

        var todayMeters = log.DistanceOn(today);
        var thisWeek = log.WeekTotal(today, _firstDayOfWeek);
        var lastWeek = log.WeekTotal(today.AddDays(-7), _firstDayOfWeek);
        var best = log.BestDay();

        _today.Text = Fmt(todayMeters);
        _week.Text = Fmt(thisWeek);
        _best.Text = best is { } b ? $"{Fmt(b.Meters)}\n{Date(b.Date)}" : "—";
        _total.Text = Fmt(log.TotalMeters);

        var weekLine = lastWeek > 0
            ? string.Format(CultureInfo.CurrentCulture, "This week is {0:+0;-0;0}% compared with last week ({1}).",
                (thisWeek - lastWeek) / lastWeek * 100, Fmt(lastWeek))
            : "Last week has no distance yet to compare with.";
        var recordLine = best is { } top && top.Date == today && todayMeters > 0
            ? " Today is your best day so far!"
            : best is { } prev && todayMeters < prev.Meters
                ? $" {Fmt(prev.Meters - todayMeters)} more to beat your best day."
                : string.Empty;
        _blurb.Text = $"Today so far is {DistanceFormatter.Compare(todayMeters)}.{recordLine}\n{weekLine}" +
                      (_odometer.Paused ? "\nTracking is paused." : string.Empty);

        _chart.SetData(log.LastDays(today, ChartDays).Select(d => new DayAmount(d.Date, d.Meters)).ToList(), Fmt, today);

        RefreshTrip(unit, today);

        var weekStart = OdometerLog.WeekStartFor(today, _firstDayOfWeek);
        Fill(_topDays, log.TopDays(LeaderboardSize).Select(d => (Date(d.Date), Fmt(d.Meters), d.Date == today)));
        Fill(_topWeeks, log.TopWeeks(LeaderboardSize, _firstDayOfWeek)
            .Select(w => (Date(w.WeekStart), Fmt(w.Meters), w.WeekStart == weekStart)));
    }

    private Control BuildScrollPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(Tiles(_scrollToday, _scrollWeek, _scrollBest, _scrollTotal), 0, 0);
        panel.Controls.Add(_scrollBlurb, 0, 1);
        panel.Controls.Add(Caption($"Last {ChartDays} days"), 0, 2);
        panel.Controls.Add(_scrollChart, 0, 3);
        panel.Controls.Add(Caption(
            $"A page is {ScrollOdometer.LinesPerPage} lines, like a printed letter-size page.\nScrolling up and scrolling down both count."), 0, 4);
        return panel;
    }

    private Control BuildHeatmapPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(8) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(_heatmapBlurb, 0, 0);
        panel.Controls.Add(_heatmap, 0, 1);
        return panel;
    }

    private void RefreshScrolling()
    {
        var pages = _tracker.Scroll.Pages;
        var today = _odometer.Today;
        var state = (pages.Revision, today, _tracker.Paused);
        if (_scrollShown == state)
        {
            return;
        }

        _scrollShown = state;
        string Fmt(double p) => PageFormatter.Format(p);
        var todayPages = pages.On(today);
        _scrollToday.Text = Fmt(todayPages);
        _scrollWeek.Text = Fmt(pages.WeekTotal(today, _firstDayOfWeek));
        _scrollBest.Text = pages.BestDay() is { } best ? $"{Fmt(best.Amount)}\n{Date(best.Date)}" : "—";
        _scrollTotal.Text = Fmt(pages.Total);
        _scrollBlurb.Text = (todayPages > 0 ? $"Today so far is {PageFormatter.Compare(todayPages)}." : "Nothing scrolled yet today.") +
                            (_tracker.Paused ? "\nTracking is paused." : string.Empty);
        _scrollChart.SetData(pages.LastDays(today, ChartDays), Fmt, today);
    }

    private void RefreshHeatmap()
    {
        var heatmap = _tracker.Heatmap;
        var monitors = _monitors();
        var state = (heatmap.Revision, _tracker.Paused, string.Join(';', monitors));
        if (_heatmapShown == state)
        {
            return;
        }

        _heatmapShown = state;
        _heatmapBlurb.Text =
            $"{DurationFormatter.Format(heatmap.TotalSeconds)} of cursor time since {Date(heatmap.StartedOn)}. " +
            "Darker means your cursor spends longer there.\n" +
            $"A still cursor counts for up to {CursorHeatmap.LongestRest.TotalSeconds:0} seconds. Point at the picture to see a spot's time." +
            (_tracker.Paused ? "\nTracking is paused." : string.Empty);
        _heatmap.SetScreens(monitors.Select(heatmap.ScreenAt).ToList());
    }

    private Control BuildTripPanel()
    {
        _tripTitle.Font = new Font(SystemFonts.MessageBoxFont ?? Control.DefaultFont, FontStyle.Bold).WithSize(12);
        _milestones.Columns.Add("Stop", 250);
        _milestones.Columns.Add("From start", 100);
        _milestones.Columns.Add("Reached", 100);

        var start = new Button { Text = "Start this route", AutoSize = true, Margin = new Padding(4, 4, 8, 4) };
        start.Click += (_, _) =>
        {
            if (_routePicker.SelectedItem is RouteChoice choice)
            {
                _startRoute(choice.Route);
                _shown = null;
                RefreshStats();
            }
        };

        var picker = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        picker.Controls.Add(new Label { Text = "Route:", AutoSize = true, Margin = new Padding(8, 10, 0, 4) });
        picker.Controls.Add(_routePicker);
        picker.Controls.Add(start);

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(_tripTitle, 0, 0);
        panel.Controls.Add(_tripStatus, 0, 1);
        panel.Controls.Add(_tripBar, 0, 2);
        panel.Controls.Add(_map, 0, 3);
        panel.Controls.Add(_milestones, 0, 4);
        panel.Controls.Add(picker, 0, 5);
        return panel;
    }

    private void RefreshTrip(DistanceUnit unit, DateOnly today)
    {
        string Fmt(double m) => DistanceFormatter.Format(m, unit);
        var log = _odometer.Log;
        var trip = _trip();
        var route = Routes.ById(trip.RouteId);
        var progress = RoadTrip.Progress(route, RoadTrip.MetersTraveled(trip, log));
        var milestones = RoadTrip.Milestones(route, trip, log);

        _tripTitle.Text = $"{route.Name} (about {Fmt(route.LengthMeters)})";
        string status;
        if (progress.Finished)
        {
            var arrived = milestones[^1].ReachedOn;
            status = $"You made it to {route.Waypoints[^1].Name}" +
                     (arrived is { } d ? $" on {Date(d)}" : string.Empty) +
                     ". Pick a new route below to keep going.";
        }
        else
        {
            var eta = RoadTrip.EstimatedArrival(progress, log, today);
            status = $"{Fmt(progress.MetersTraveled)} traveled, {progress.Fraction:P0} of the way. " +
                     $"Last stop: {progress.LastReached.Name}.\n" +
                     $"Next stop: {progress.NextWaypoint!.Name}, {Fmt(progress.MetersToNext)} to go.\n" +
                     (eta is { } e
                         ? $"At your pace over the last two weeks, you'll arrive around {Date(e)}."
                         : "Keep moving for a day or two to see when you'll arrive.");
        }

        _tripStatus.Text = $"{route.Description}\nStarted {Date(trip.StartedOn)}. {status}";
        _tripBar.Value = (int)Math.Round(progress.Fraction * _tripBar.Maximum);
        _map.SetProgress(progress);

        RefreshMilestones(trip, progress, milestones, unit);
        RefreshPicker(trip, route, unit);
    }

    private void RefreshMilestones(TripState trip, TripProgress progress, IReadOnlyList<MilestoneStatus> milestones, DistanceUnit unit)
    {
        // Only rebuild when a stop is reached, so the list doesn't jump while you scroll it.
        var key = (trip, progress.ReachedCount, unit);
        if (_milestonesShown == key)
        {
            return;
        }

        _milestonesShown = key;
        string Fmt(double m) => DistanceFormatter.Format(m, unit);
        _milestones.BeginUpdate();
        _milestones.Items.Clear();
        foreach (var m in milestones)
        {
            var item = new ListViewItem(new[]
            {
                m.Waypoint.Name,
                Fmt(m.Waypoint.MetersFromStart),
                m.ReachedOn is { } d ? Date(d) : "—",
            });
            if (m.ReachedOn is null)
            {
                item.ForeColor = SystemColors.GrayText;
            }

            _milestones.Items.Add(item);
        }

        _milestones.EndUpdate();
    }

    private void RefreshPicker(TripState trip, Route route, DistanceUnit unit)
    {
        // Leave the user's choice alone unless the trip or the units changed.
        var key = (trip, unit);
        if (_pickerShown == key)
        {
            return;
        }

        _pickerShown = key;
        _routePicker.BeginUpdate();
        _routePicker.Items.Clear();
        foreach (var r in Routes.All)
        {
            var choice = new RouteChoice(r) { Unit = unit };
            _routePicker.Items.Add(choice);
            if (r.Id == route.Id)
            {
                _routePicker.SelectedItem = choice;
            }
        }

        _routePicker.EndUpdate();
    }

    /// <summary>A route in the drop-down, shown with its length.</summary>
    private sealed class RouteChoice(Route route)
    {
        public Route Route { get; } = route;

        public DistanceUnit Unit { get; set; }

        public override string ToString() => $"{Route.Name} ({DistanceFormatter.Format(Route.LengthMeters, Unit)})";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Closing just hides the window; the app keeps running in the tray.
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refresh.Dispose();
            _bold?.Dispose();
        }

        base.Dispose(disposing);
    }

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void Fill(ListView list, IEnumerable<(string When, string Distance, bool IsCurrent)> rows)
    {
        list.BeginUpdate();
        list.Items.Clear();
        var rank = 1;
        foreach (var (when, distance, isCurrent) in rows)
        {
            var item = new ListViewItem(new[] { $"#{rank++}", when, distance });
            if (isCurrent)
            {
                item.Font = _bold ??= new Font(list.Font, FontStyle.Bold);
            }

            list.Items.Add(item);
        }

        list.EndUpdate();
    }

    private static Label ValueLabel() => new()
    {
        AutoSize = true,
        Font = new Font(SystemFonts.MessageBoxFont ?? Control.DefaultFont, FontStyle.Bold).WithSize(14),
        Margin = new Padding(8, 0, 8, 8),
    };

    private static Label Caption(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = SystemColors.GrayText,
        Margin = new Padding(8, 8, 8, 2),
    };

    private static TableLayoutPanel Tiles(Label today, Label week, Label best, Label total)
    {
        var tiles = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, AutoSize = true };
        for (var i = 0; i < 4; i++)
        {
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        AddTile(tiles, 0, "Today", today);
        AddTile(tiles, 1, "This week", week);
        AddTile(tiles, 2, "Best day", best);
        AddTile(tiles, 3, "All time", total);
        return tiles;
    }

    private static void AddTile(TableLayoutPanel tiles, int column, string caption, Label value)
    {
        tiles.Controls.Add(Caption(caption), column, 0);
        tiles.Controls.Add(value, column, 1);
    }

    private static ListView Leaderboard(string whenHeader)
    {
        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            Margin = new Padding(8, 2, 8, 8),
        };
        list.Columns.Add("Rank", 50);
        list.Columns.Add(whenHeader, 120);
        list.Columns.Add("Distance", 100);
        return list;
    }
}

internal static class FontExtensions
{
    public static Font WithSize(this Font font, float size)
    {
        var resized = new Font(font.FontFamily, size, font.Style);
        font.Dispose();
        return resized;
    }
}
