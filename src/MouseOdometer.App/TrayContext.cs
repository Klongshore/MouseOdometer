using System.Globalization;
using Microsoft.Win32;
using MouseOdometer.Core;

namespace MouseOdometer.App;

/// <summary>The whole app: a tray icon, its menu, the mouse hook, and saving.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(60);

    private readonly IOdometerStore _store;
    private readonly IHeatmapStore _heatmapStore;
    private readonly Win32DisplayInfo _display = new();
    private readonly MouseTracker _tracker;
    private readonly Odometer _odometer;
    private readonly MouseHook _hook;
    private readonly NotifyIcon _tray;
    private readonly Icon _trayIcon;
    private readonly Icon _windowIcon;
    private readonly System.Windows.Forms.Timer _saveTimer;
    private readonly System.Windows.Forms.Timer _tooltipTimer;
    private readonly DayOfWeek _firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
    private readonly ToolStripMenuItem _todayItem = Info();
    private readonly ToolStripMenuItem _weekItem = Info();
    private readonly ToolStripMenuItem _bestItem = Info();
    private readonly ToolStripMenuItem _scrollItem = Info();
    private readonly ToolStripMenuItem _milesItem = new("Miles");
    private readonly ToolStripMenuItem _kilometersItem = new("Kilometers");
    private readonly ToolStripMenuItem _pauseItem = new("Pause tracking");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private readonly ToolStripMenuItem _tripItem = Info();
    private readonly ToolStripMenuItem _routesMenu = new("Road trip route");
    private DistanceUnit _unit;
    private TripState _trip;
    private bool _tripChanged;
    private int _announcedStops;
    private long _savedRevision;
    private long _savedPagesRevision;
    private long _savedHeatmapRevision;
    private bool _unitChanged;
    private StatsForm? _stats;

    public TrayContext(IOdometerStore store, IHeatmapStore heatmapStore)
    {
        _store = store;
        _heatmapStore = heatmapStore;
        var saved = store.Load();
        _unit = saved.Unit;
        var log = new OdometerLog(saved.DailyMeters);
        _savedRevision = log.Revision;
        _odometer = new Odometer(_display, TimeProvider.System, log);
        _tracker = new MouseTracker(
            _odometer,
            new ScrollOdometer(TimeProvider.System, new DailyTally(saved.DailyPages)),
            new CursorHeatmap(_display, TimeProvider.System, heatmapStore.Load()));

        // A trip starts the first time the app runs, on the default route.
        if (saved.Trip is { } trip && Routes.All.Any(r => r.Id == trip.RouteId))
        {
            _trip = trip;
        }
        else
        {
            _trip = new TripState(Routes.Default.Id, log.TotalMeters, _odometer.Today);
            _tripChanged = true;
        }

        _announcedStops = CurrentTrip().ReachedCount; // only announce stops reached from now on

        _trayIcon = OdometerIcon.Create(SystemInformation.SmallIconSize.Width);
        _windowIcon = OdometerIcon.Create(32);

        _tray = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Mouse Odometer",
            ContextMenuStrip = BuildMenu(),
            Visible = true,
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowStats();
            }
        };

        _hook = new MouseHook();
        _hook.Moved += _tracker.RecordMove;
        _hook.MovedByOtherInput += _tracker.ForgetPosition;
        _hook.Scrolled += (point, delta) => _tracker.RecordWheel(point, delta, SystemInformation.MouseWheelScrollLines);

        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionEnding += OnSessionEnding;

        _saveTimer = new System.Windows.Forms.Timer { Interval = (int)SaveInterval.TotalMilliseconds };
        _saveTimer.Tick += (_, _) => SaveIfChanged();
        _saveTimer.Start();

        _tooltipTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        _tooltipTimer.Tick += (_, _) =>
        {
            UpdateTooltip();
            AnnounceNewStops();
        };
        _tooltipTimer.Start();
        UpdateTooltip();

        if (saved.DailyMeters.Count == 0)
        {
            _tray.ShowBalloonTip(
                5000,
                "Mouse Odometer is running",
                $"It's counting how far your cursor travels, and your road trip along the {Routes.Default.Name} has begun. Click the tray icon for your stats.",
                ToolTipIcon.Info);
        }
    }

    private string Format(double meters) => DistanceFormatter.Format(meters, _unit);

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Opening += (_, _) => UpdateMenu();

        var units = new ToolStripMenuItem("Units");
        _milesItem.Click += (_, _) => SetUnit(DistanceUnit.Miles);
        _kilometersItem.Click += (_, _) => SetUnit(DistanceUnit.Kilometers);
        units.DropDownItems.AddRange(new ToolStripItem[] { _milesItem, _kilometersItem });

        _pauseItem.Click += (_, _) => _tracker.Paused = !_tracker.Paused;
        _startupItem.Click += (_, _) => ToggleStartup();

        var stats = new ToolStripMenuItem("Show stats…", null, (_, _) => ShowStats()) { Font = new Font(menu.Font, FontStyle.Bold) };

        foreach (var route in Routes.All)
        {
            var item = new ToolStripMenuItem(route.Name) { Tag = route };
            item.Click += (_, _) => StartRoute(route);
            _routesMenu.DropDownItems.Add(item);
        }

        menu.Items.AddRange(new ToolStripItem[]
        {
            _todayItem,
            _weekItem,
            _bestItem,
            _scrollItem,
            _tripItem,
            new ToolStripSeparator(),
            stats,
            _routesMenu,
            units,
            _pauseItem,
            _startupItem,
            new ToolStripMenuItem("About…", null, (_, _) => ShowAbout()),
            new ToolStripSeparator(),
            new ToolStripMenuItem("Exit", null, (_, _) => ExitThread()),
        });
        return menu;
    }

    private void UpdateMenu()
    {
        var log = _odometer.Log;
        var today = _odometer.Today;
        var best = log.BestDay();
        _todayItem.Text = $"Today: {Format(log.DistanceOn(today))}";
        _weekItem.Text = $"This week: {Format(log.WeekTotal(today, _firstDayOfWeek))}";
        _bestItem.Text = best is { } b
            ? $"Best day: {Format(b.Meters)} ({b.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})"
            : "Best day: none yet";
        _scrollItem.Text = $"Scrolled today: {PageFormatter.Format(_tracker.Scroll.Pages.On(today))}";
        var progress = CurrentTrip();
        _tripItem.Text = progress.Finished
            ? $"Trip: arrived at {progress.Route.Waypoints[^1].Name}!"
            : $"Trip: {Format(progress.MetersToNext)} to {progress.NextWaypoint!.Name}";
        foreach (ToolStripMenuItem item in _routesMenu.DropDownItems)
        {
            var route = (Route)item.Tag!;
            item.Text = $"{route.Name} ({Format(route.LengthMeters)})";
            item.Checked = route.Id == _trip.RouteId;
        }

        _milesItem.Checked = _unit == DistanceUnit.Miles;
        _kilometersItem.Checked = _unit == DistanceUnit.Kilometers;
        _pauseItem.Checked = _odometer.Paused;
        try
        {
            _startupItem.Checked = StartupRegistration.IsEnabled;
        }
        catch (Exception)
        {
            _startupItem.Enabled = false;
        }
    }

    private void UpdateTooltip()
    {
        var log = _odometer.Log;
        var today = _odometer.Today;
        var text = $"Mouse Odometer{(_odometer.Paused ? " (paused)" : string.Empty)}\n" +
                   $"Today: {Format(log.DistanceOn(today))}\n" +
                   $"Week: {Format(log.WeekTotal(today, _firstDayOfWeek))}";
        _tray.Text = text.Length <= 127 ? text : text[..127];
    }

    private TripProgress CurrentTrip() =>
        RoadTrip.Progress(Routes.ById(_trip.RouteId), RoadTrip.MetersTraveled(_trip, _odometer.Log));

    /// <summary>Starts a route from here. Asks first if that would throw away a trip in progress.</summary>
    private void StartRoute(Route route)
    {
        var current = CurrentTrip();
        if (current.MetersTraveled > 0 && !current.Finished)
        {
            var question = route.Id == _trip.RouteId
                ? $"Start {route.Name} again from the beginning?"
                : $"Switch to {route.Name}?";
            var answer = MessageBox.Show(
                $"{question}\n\nYou're {current.Fraction:P0} of the way along {current.Route.Name}, and that progress will be lost.",
                "Mouse Odometer road trip", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        _trip = new TripState(route.Id, _odometer.Log.TotalMeters, _odometer.Today);
        _tripChanged = true;
        _announcedStops = 1;
        SaveIfChanged();
        _stats?.RefreshStats();
        _tray.ShowBalloonTip(5000, $"Road trip: {route.Name}",
            $"You're at {route.Waypoints[0].Name}. Next stop: {route.Waypoints[1].Name}, {Format(route.Waypoints[1].MetersFromStart)} away.",
            ToolTipIcon.Info);
    }

    private void AnnounceNewStops()
    {
        var progress = CurrentTrip();
        if (progress.ReachedCount <= _announcedStops)
        {
            return;
        }

        _announcedStops = progress.ReachedCount;
        if (progress.Finished)
        {
            _tray.ShowBalloonTip(8000, $"You finished {progress.Route.Name}!",
                $"You made it to {progress.LastReached.Name}. Pick your next route from the tray menu.",
                ToolTipIcon.Info);
        }
        else
        {
            _tray.ShowBalloonTip(6000, $"You reached {progress.LastReached.Name}",
                $"{progress.Fraction:P0} of {progress.Route.Name} done. Next stop: {progress.NextWaypoint!.Name}, {Format(progress.MetersToNext)} away.",
                ToolTipIcon.Info);
        }
    }

    private void SetUnit(DistanceUnit unit)
    {
        if (_unit == unit)
        {
            return;
        }

        _unit = unit;
        _unitChanged = true;
        UpdateTooltip();
        _stats?.RefreshStats();
        SaveIfChanged();
    }

    private void ToggleStartup()
    {
        try
        {
            StartupRegistration.Set(!StartupRegistration.IsEnabled);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't change the startup setting:\n{ex.Message}", "Mouse Odometer",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowStats()
    {
        _stats ??= new StatsForm(
            _tracker, _display.ConnectedBounds, () => _unit, _firstDayOfWeek, _windowIcon, () => _trip, StartRoute);
        _stats.Show();
        if (_stats.WindowState == FormWindowState.Minimized)
        {
            _stats.WindowState = FormWindowState.Normal;
        }

        _stats.Activate();
        _stats.RefreshStats();
    }

    private void ShowAbout()
    {
        var file = _store is JsonOdometerStore json ? json.FilePath : "(not saved)";
        var monitors = string.Join("\n", _display.DescribeAll());
        MessageBox.Show(
            "Mouse Odometer counts how far your cursor travels on screen, using each monitor's real size, how many pages you scroll, and where on screen your cursor spends its time.\n\n" +
            $"Monitors:\n{monitors}\n\nYour totals are saved in:\n{file}\n\nThe heatmap is saved beside it, in heatmap.json. Nothing leaves this PC.",
            "About Mouse Odometer",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void SaveIfChanged()
    {
        SaveTotalsIfChanged();
        SaveHeatmapIfChanged();
    }

    private void SaveHeatmapIfChanged()
    {
        var heatmap = _tracker.Heatmap;
        if (heatmap.Revision == _savedHeatmapRevision)
        {
            return;
        }

        try
        {
            _heatmapStore.Save(heatmap.Snapshot());
            _savedHeatmapRevision = heatmap.Revision;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Try again at the next save; the heatmap is still in memory.
        }
    }

    private void SaveTotalsIfChanged()
    {
        var pages = _tracker.Scroll.Pages;
        if (_odometer.Log.Revision == _savedRevision && pages.Revision == _savedPagesRevision && !_unitChanged && !_tripChanged)
        {
            return;
        }

        try
        {
            _store.Save(new OdometerSnapshot(_unit, _odometer.Log.Snapshot(), _trip, pages.Snapshot()));
            _savedRevision = _odometer.Log.Revision;
            _savedPagesRevision = pages.Revision;
            _unitChanged = false;
            _tripChanged = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Try again at the next save; the totals are still in memory.
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        _display.Invalidate();
        _tracker.ForgetPosition();
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e) => _tracker.ForgetPosition();

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        _tracker.ForgetPosition();
        if (e.Mode == PowerModes.Suspend)
        {
            SaveIfChanged();
        }
    }

    private void OnSessionEnding(object? sender, SessionEndingEventArgs e) => SaveIfChanged();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SaveIfChanged();
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionEnding -= OnSessionEnding;
            _hook.Dispose();
            _saveTimer.Dispose();
            _tooltipTimer.Dispose();
            _stats?.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _trayIcon.Dispose();
            _windowIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void ExitThreadCore()
    {
        SaveIfChanged();
        _tray.Visible = false;
        base.ExitThreadCore();
    }

    private static ToolStripMenuItem Info() => new() { Enabled = false };
}
