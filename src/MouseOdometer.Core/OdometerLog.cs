namespace MouseOdometer.Core;

public readonly record struct DayTotal(DateOnly Date, double Meters);

public readonly record struct WeekTotal(DateOnly WeekStart, double Meters);

/// <summary>
/// Daily distance totals and the stats built on them (today, this week, best day, leaderboards).
/// Not thread-safe: the app uses it only from its UI thread.
/// </summary>
public sealed class OdometerLog
{
    private readonly Dictionary<DateOnly, double> _days = new();

    public OdometerLog(IEnumerable<KeyValuePair<DateOnly, double>>? days = null)
    {
        if (days is null)
        {
            return;
        }

        foreach (var (date, meters) in days)
        {
            Add(date, meters);
        }

        Revision = 0;
    }

    /// <summary>Goes up every time distance is added, so callers can tell when to save.</summary>
    public long Revision { get; private set; }

    public double TotalMeters => _days.Values.Sum();

    public void Add(DateOnly date, double meters)
    {
        if (!double.IsFinite(meters) || meters <= 0)
        {
            return;
        }

        _days[date] = DistanceOn(date) + meters;
        Revision++;
    }

    public double DistanceOn(DateOnly date) => _days.TryGetValue(date, out var meters) ? meters : 0;

    public static DateOnly WeekStartFor(DateOnly date, DayOfWeek firstDayOfWeek) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7));

    public double WeekTotal(DateOnly anyDayInWeek, DayOfWeek firstDayOfWeek)
    {
        var start = WeekStartFor(anyDayInWeek, firstDayOfWeek);
        var end = start.AddDays(7);
        return _days.Where(d => d.Key >= start && d.Key < end).Sum(d => d.Value);
    }

    public DayTotal? BestDay() => TopDays(1).Cast<DayTotal?>().FirstOrDefault();

    /// <summary>Longest days first; ties go to the earlier day, which got there first.</summary>
    public IReadOnlyList<DayTotal> TopDays(int count) => _days
        .Where(d => d.Value > 0)
        .OrderByDescending(d => d.Value)
        .ThenBy(d => d.Key)
        .Take(count)
        .Select(d => new DayTotal(d.Key, d.Value))
        .ToList();

    /// <summary>Your weekly leaderboard against yourself: longest weeks first.</summary>
    public IReadOnlyList<WeekTotal> TopWeeks(int count, DayOfWeek firstDayOfWeek) => _days
        .Where(d => d.Value > 0)
        .GroupBy(d => WeekStartFor(d.Key, firstDayOfWeek))
        .Select(g => new WeekTotal(g.Key, g.Sum(d => d.Value)))
        .OrderByDescending(w => w.Meters)
        .ThenBy(w => w.WeekStart)
        .Take(count)
        .ToList();

    /// <summary>The last <paramref name="count"/> days ending today, oldest first, with zero for idle days.</summary>
    public IReadOnlyList<DayTotal> LastDays(DateOnly today, int count) => Enumerable
        .Range(0, Math.Max(0, count))
        .Select(i => today.AddDays(i - count + 1))
        .Select(date => new DayTotal(date, DistanceOn(date)))
        .ToList();

    public IReadOnlyDictionary<DateOnly, double> Snapshot() => new Dictionary<DateOnly, double>(_days);
}
