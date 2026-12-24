namespace MouseOdometer.Core;

/// <summary>
/// Turns a stream of cursor positions into physical distance and adds it to today's total.
/// Not thread-safe: feed it from one thread (the app's UI thread, where the mouse hook runs).
/// </summary>
public sealed class Odometer
{
    /// <summary>
    /// If no movement arrived for this long and the cursor is somewhere else, movement was missed
    /// (sleep, lock screen, an admin window that hides input from us), so start fresh instead of
    /// counting one long straight line.
    /// </summary>
    public static readonly TimeSpan MaxGapBetweenMoves = TimeSpan.FromSeconds(1);

    private readonly IDisplayInfo _display;
    private readonly TimeProvider _time;
    private readonly OdometerLog _log;
    private PixelPoint? _last;
    private DateTimeOffset _lastMoveUtc;
    private bool _paused;

    public Odometer(IDisplayInfo display, TimeProvider time, OdometerLog log)
    {
        _display = display ?? throw new ArgumentNullException(nameof(display));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    public OdometerLog Log => _log;

    public DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public bool Paused
    {
        get => _paused;
        set
        {
            _paused = value;
            ForgetPosition();
        }
    }

    /// <summary>Call for every mouse move, with the new cursor position.</summary>
    public void RecordMove(PixelPoint point)
    {
        if (_paused)
        {
            return;
        }

        var display = _display.GetDisplayAt(point);
        var current = display.Bounds.Clamp(point);
        var now = _time.GetUtcNow();

        if (_last is { } last && current != last && now - _lastMoveUtc <= MaxGapBetweenMoves)
        {
            var dxInches = (current.X - last.X) / SaneDpi(display.DpiX);
            var dyInches = (current.Y - last.Y) / SaneDpi(display.DpiY);
            var meters = Math.Sqrt(dxInches * dxInches + dyInches * dyInches) * DistanceFormatter.MetersPerInch;
            _log.Add(Today, meters);
        }

        _last = current;
        _lastMoveUtc = now;
    }

    /// <summary>Call when the cursor may have jumped (touch, pen, software moves, lock, sleep, display change).</summary>
    public void ForgetPosition() => _last = null;

    private static double SaneDpi(double dpi) =>
        double.IsFinite(dpi) && dpi >= 50 && dpi <= 1000 ? dpi : DisplayMetrics.FallbackDpi;
}
