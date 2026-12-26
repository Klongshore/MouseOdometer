namespace MouseOdometer.Core;

public readonly record struct DayAmount(DateOnly Date, double Amount);

/// <summary>
/// A running total for every day of something that only goes up, such as metres or pages.
/// Not thread-safe: the app uses it only from its UI thread.
/// </summary>
public sealed class DailyTally
{
    private readonly Dictionary<DateOnly, double> _days = new();

    public DailyTally(IEnumerable<KeyValuePair<DateOnly, double>>? days = null)
    {
        foreach (var (date, amount) in days ?? [])
        {
            Add(date, amount);
        }

        Revision = 0;
    }

    /// <summary>Goes up every time something is added, so callers can tell when to save.</summary>
    public long Revision { get; private set; }

    public double Total => _days.Values.Sum();

    public void Add(DateOnly date, double amount)
    {
        if (!double.IsFinite(amount) || amount <= 0)
        {
            return;
        }

        _days[date] = On(date) + amount;
        Revision++;
    }

    public double On(DateOnly date) => _days.TryGetValue(date, out var amount) ? amount : 0;

    public static DateOnly WeekStartFor(DateOnly date, DayOfWeek firstDayOfWeek) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + 7) % 7));

    public double WeekTotal(DateOnly anyDayInWeek, DayOfWeek firstDayOfWeek)
    {
        var start = WeekStartFor(anyDayInWeek, firstDayOfWeek);
        var end = start.AddDays(7);
        return _days.Where(d => d.Key >= start && d.Key < end).Sum(d => d.Value);
    }

    public DayAmount? BestDay() => TopDays(1).Cast<DayAmount?>().FirstOrDefault();

    /// <summary>Biggest days first; ties go to the earlier day, which got there first.</summary>
    public IReadOnlyList<DayAmount> TopDays(int count) => _days
        .Where(d => d.Value > 0)
        .OrderByDescending(d => d.Value)
        .ThenBy(d => d.Key)
        .Take(count)
        .Select(d => new DayAmount(d.Key, d.Value))
        .ToList();

    /// <summary>Your weekly leaderboard against yourself: biggest weeks first, each dated by its first day.</summary>
    public IReadOnlyList<DayAmount> TopWeeks(int count, DayOfWeek firstDayOfWeek) => _days
        .Where(d => d.Value > 0)
        .GroupBy(d => WeekStartFor(d.Key, firstDayOfWeek))
        .Select(g => new DayAmount(g.Key, g.Sum(d => d.Value)))
        .OrderByDescending(w => w.Amount)
        .ThenBy(w => w.Date)
        .Take(count)
        .ToList();

    /// <summary>The last <paramref name="count"/> days ending today, oldest first, with zero for idle days.</summary>
    public IReadOnlyList<DayAmount> LastDays(DateOnly today, int count) => Enumerable
        .Range(0, Math.Max(0, count))
        .Select(i => today.AddDays(i - count + 1))
        .Select(date => new DayAmount(date, On(date)))
        .ToList();

    public IReadOnlyDictionary<DateOnly, double> Snapshot() => new Dictionary<DateOnly, double>(_days);
}
