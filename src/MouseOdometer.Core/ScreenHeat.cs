namespace MouseOdometer.Core;

/// <summary>How long the cursor has spent in each cell of a grid laid over one monitor.</summary>
public sealed class ScreenHeat
{
    /// <summary>Cells along the monitor's longer side. The shorter side gets enough to keep cells square.</summary>
    private const int CellsOnLongSide = 64;

    private readonly double[] _seconds;

    public ScreenHeat(PixelRect bounds)
        : this(bounds, null)
    {
    }

    private ScreenHeat(PixelRect bounds, IReadOnlyList<double>? seconds)
    {
        if (bounds.IsEmpty)
        {
            throw new ArgumentException("A monitor must have a size.", nameof(bounds));
        }

        Bounds = bounds;
        double longSide = Math.Max(bounds.Width, bounds.Height);
        var cellSize = Math.Max(1, longSide / CellsOnLongSide);
        Columns = Math.Max(1, (int)Math.Round(bounds.Width / cellSize));
        Rows = Math.Max(1, (int)Math.Round(bounds.Height / cellSize));
        _seconds = new double[Columns * Rows];
        if (seconds is null)
        {
            return;
        }

        if (seconds.Count != _seconds.Length)
        {
            throw new ArgumentException("The saved grid doesn't fit this monitor.", nameof(seconds));
        }

        for (var i = 0; i < _seconds.Length; i++)
        {
            _seconds[i] = double.IsFinite(seconds[i]) && seconds[i] > 0 ? seconds[i] : 0;
        }
    }

    /// <summary>The monitor's area in physical pixels, which is also how we recognise it next time.</summary>
    public PixelRect Bounds { get; }

    public int Columns { get; }

    public int Rows { get; }

    public double TotalSeconds => _seconds.Sum();

    public double BusiestSeconds => _seconds.Max();

    /// <summary>Every cell's seconds, row by row from the top left.</summary>
    public IReadOnlyList<double> Seconds => _seconds;

    /// <summary>Rebuilds a saved grid, or returns null if the numbers don't fit the monitor.</summary>
    public static ScreenHeat? Restore(PixelRect bounds, IReadOnlyList<double> seconds)
    {
        try
        {
            return new ScreenHeat(bounds, seconds);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public double SecondsAt(int column, int row) => _seconds[row * Columns + column];

    internal void Add(PixelPoint point, double seconds)
    {
        var inside = Bounds.Clamp(point);
        var column = (int)((long)(inside.X - Bounds.Left) * Columns / Bounds.Width);
        var row = (int)((long)(inside.Y - Bounds.Top) * Rows / Bounds.Height);
        _seconds[row * Columns + column] += seconds;
    }

    internal ScreenHeat Copy() => new(Bounds, _seconds);
}

/// <summary>Turns time into how strongly to colour a cell.</summary>
public static class HeatScale
{
    /// <summary>
    /// 0 for an untouched cell up to 1 for the busiest. A cube root, because a few cells hold most of
    /// the time and a straight scale would leave everywhere else looking empty.
    /// </summary>
    public static double Level(double seconds, double busiest) =>
        seconds > 0 && busiest > 0 ? Math.Cbrt(Math.Min(1, seconds / busiest)) : 0;
}
