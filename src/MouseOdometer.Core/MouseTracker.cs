namespace MouseOdometer.Core;

/// <summary>Everything the app counts, fed from one mouse hook and paused together.</summary>
public sealed class MouseTracker
{
    public MouseTracker(Odometer odometer, ScrollOdometer scroll, CursorHeatmap heatmap)
    {
        Odometer = odometer ?? throw new ArgumentNullException(nameof(odometer));
        Scroll = scroll ?? throw new ArgumentNullException(nameof(scroll));
        Heatmap = heatmap ?? throw new ArgumentNullException(nameof(heatmap));
    }

    public Odometer Odometer { get; }

    public ScrollOdometer Scroll { get; }

    public CursorHeatmap Heatmap { get; }

    public bool Paused
    {
        get => Odometer.Paused;
        set
        {
            Odometer.Paused = value;
            Scroll.Paused = value;
            Heatmap.Paused = value;
        }
    }

    public void RecordMove(PixelPoint point)
    {
        Odometer.RecordMove(point);
        Heatmap.RecordPosition(point);
    }

    /// <summary>Call for every vertical wheel event, with where the cursor is.</summary>
    public void RecordWheel(PixelPoint point, int wheelDelta, int linesPerNotch)
    {
        Scroll.RecordWheel(wheelDelta, linesPerNotch);
        Heatmap.RecordPosition(point);
    }

    /// <summary>Call when the cursor may have jumped (touch, pen, software moves, lock, sleep, display change).</summary>
    public void ForgetPosition()
    {
        Odometer.ForgetPosition();
        Heatmap.ForgetPosition();
    }
}
