namespace MouseOdometer.Core;

public readonly record struct DayTotal(DateOnly Date, double Meters);

public readonly record struct WeekTotal(DateOnly WeekStart, double Meters);

/// <summary>
/// Daily distance totals and the stats built on them (today, this week, best day, leaderboards).
/// Not thread-safe: the app uses it only from its UI thread.
/// </summary>
public sealed class OdometerLog
{
    private readonly DailyTally _meters;

    public OdometerLog(IEnumerable<KeyValuePair<DateOnly, double>>? days = null) => _meters = new DailyTally(days);

    /// <summary>Goes up every time distance is added, so callers can tell when to save.</summary>
    public long Revision => _meters.Revision;

    public double TotalMeters => _meters.Total;

    public void Add(DateOnly date, double meters) => _meters.Add(date, meters);

    public double DistanceOn(DateOnly date) => _meters.On(date);

    public static DateOnly WeekStartFor(DateOnly date, DayOfWeek firstDayOfWeek) =>
        DailyTally.WeekStartFor(date, firstDayOfWeek);

    public double WeekTotal(DateOnly anyDayInWeek, DayOfWeek firstDayOfWeek) =>
        _meters.WeekTotal(anyDayInWeek, firstDayOfWeek);

    public DayTotal? BestDay() => TopDays(1).Cast<DayTotal?>().FirstOrDefault();

    /// <summary>Longest days first; ties go to the earlier day, which got there first.</summary>
    public IReadOnlyList<DayTotal> TopDays(int count) => ToDayTotals(_meters.TopDays(count));

    /// <summary>Your weekly leaderboard against yourself: longest weeks first.</summary>
    public IReadOnlyList<WeekTotal> TopWeeks(int count, DayOfWeek firstDayOfWeek) =>
        _meters.TopWeeks(count, firstDayOfWeek).Select(w => new WeekTotal(w.Date, w.Amount)).ToList();

    /// <summary>The last <paramref name="count"/> days ending today, oldest first, with zero for idle days.</summary>
    public IReadOnlyList<DayTotal> LastDays(DateOnly today, int count) => ToDayTotals(_meters.LastDays(today, count));

    public IReadOnlyDictionary<DateOnly, double> Snapshot() => _meters.Snapshot();

    private static List<DayTotal> ToDayTotals(IEnumerable<DayAmount> days) =>
        days.Select(d => new DayTotal(d.Date, d.Amount)).ToList();
}
