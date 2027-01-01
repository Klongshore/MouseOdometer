namespace MouseOdometer.Core;

/// <summary>The heatmap as it is saved: when it began and one grid per monitor.</summary>
public sealed record HeatmapSnapshot(DateOnly StartedOn, IReadOnlyList<ScreenHeat> Screens);

/// <summary>
/// Adds up how long the cursor stays in each part of each monitor.
/// Not thread-safe: feed it from one thread (the app's UI thread, where the mouse hook runs).
/// </summary>
public sealed class CursorHeatmap
{
    /// <summary>
    /// The most time one rest can earn, so a mouse parked while you type or step away
    /// doesn't drown out everywhere else.
    /// </summary>
    public static readonly TimeSpan LongestRest = TimeSpan.FromSeconds(10);

    private readonly IDisplayInfo _display;
    private readonly TimeProvider _time;
    private readonly Dictionary<PixelRect, ScreenHeat> _screens = new();
    private PixelPoint? _last;
    private DateTimeOffset _lastUtc;
    private bool _paused;

    public CursorHeatmap(IDisplayInfo display, TimeProvider time, HeatmapSnapshot? saved = null)
    {
        _display = display ?? throw new ArgumentNullException(nameof(display));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        StartedOn = saved?.StartedOn ?? DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        foreach (var screen in saved?.Screens ?? [])
        {
            _screens[screen.Bounds] = screen.Copy();
        }
    }

    public DateOnly StartedOn { get; }

    /// <summary>Goes up every time a cell gains time, so callers can tell when to save or redraw.</summary>
    public long Revision { get; private set; }

    public double TotalSeconds => _screens.Values.Sum(s => s.TotalSeconds);

    public bool Paused
    {
        get => _paused;
        set
        {
            _paused = value;
            ForgetPosition();
        }
    }

    /// <summary>
    /// Call whenever the cursor is known to be somewhere: on every move, and on every scroll, which
    /// shows you're still there. The time since the last call goes to the place the cursor was then.
    /// </summary>
    public void RecordPosition(PixelPoint point)
    {
        if (_paused)
        {
            return;
        }

        var now = _time.GetUtcNow();
        if (_last is { } last)
        {
            var seconds = Math.Min((now - _lastUtc).TotalSeconds, LongestRest.TotalSeconds);
            var bounds = _display.GetDisplayAt(last).Bounds;
            if (seconds > 0 && !bounds.IsEmpty)
            {
                GridFor(bounds).Add(last, seconds);
                Revision++;
            }
        }

        _last = point;
        _lastUtc = now;
    }

    /// <summary>Call when the cursor may have jumped (touch, pen, software moves, lock, sleep, display change).</summary>
    public void ForgetPosition() => _last = null;

    /// <summary>The map for the monitor with these bounds, blank if the cursor hasn't been there.</summary>
    public ScreenHeat ScreenAt(PixelRect bounds) =>
        _screens.TryGetValue(bounds, out var screen) ? screen : new ScreenHeat(bounds);

    public HeatmapSnapshot Snapshot() => new(StartedOn, _screens.Values.Select(s => s.Copy()).ToList());

    private ScreenHeat GridFor(PixelRect bounds)
    {
        if (!_screens.TryGetValue(bounds, out var screen))
        {
            _screens[bounds] = screen = new ScreenHeat(bounds);
        }

        return screen;
    }
}
