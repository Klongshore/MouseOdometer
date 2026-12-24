namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class OdometerLogTests
{
    // 2026-12-14 is a Monday.
    private static readonly DateOnly Sunday13 = new(2026, 12, 13);
    private static readonly DateOnly Monday14 = new(2026, 12, 14);
    private static readonly DateOnly Wednesday16 = new(2026, 12, 16);
    private static readonly DateOnly Saturday19 = new(2026, 12, 19);
    private static readonly DateOnly Sunday20 = new(2026, 12, 20);

    [TestMethod]
    public void SameDay_DistanceAddedTwice_KeepsTheRunningTotal()
    {
        var log = new OdometerLog();

        log.Add(Monday14, 10);
        log.Add(Monday14, 5.5);

        Assert.AreEqual(15.5, log.DistanceOn(Monday14));
    }

    [TestMethod]
    [DataRow(-3.0)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void EmptyLog_NonsenseDistanceAdded_IsIgnored(double meters)
    {
        var log = new OdometerLog();

        log.Add(Monday14, meters);

        Assert.AreEqual(0, log.DistanceOn(Monday14));
    }

    [TestMethod]
    public void EmptyLog_BestDayAsked_HasNone()
    {
        Assert.IsNull(new OdometerLog().BestDay());
    }

    [TestMethod]
    public void SeveralDays_BestDayAsked_ReturnsTheLongestDay()
    {
        var log = LogWith((Sunday13, 100), (Monday14, 250), (Wednesday16, 180));

        Assert.AreEqual(new DayTotal(Monday14, 250), log.BestDay());
    }

    [TestMethod]
    public void TwoDaysTiedForBest_BestDayAsked_TheEarlierDayKeepsTheRecord()
    {
        var log = LogWith((Wednesday16, 250), (Monday14, 250));

        Assert.AreEqual(Monday14, log.BestDay()!.Value.Date);
    }

    [TestMethod]
    [DataRow(DayOfWeek.Monday, 600.0, DisplayName = "Week starts Monday: Mon 14 to Sun 20")]
    [DataRow(DayOfWeek.Sunday, 500.0, DisplayName = "Week starts Sunday: Sun 13 to Sat 19")]
    public void DaysSpanningTwoWeeks_WeekTotalAskedForWednesday_SumsOnlyThatWeek(DayOfWeek firstDay, double expected)
    {
        var log = LogWith((Sunday13, 100), (Monday14, 100), (Wednesday16, 100), (Saturday19, 200), (Sunday20, 200));

        Assert.AreEqual(expected, log.WeekTotal(Wednesday16, firstDay));
    }

    [TestMethod]
    public void DaysInThreeWeeks_TopWeeksAsked_RanksWholeWeeksLongestFirst()
    {
        var log = LogWith(
            (new DateOnly(2026, 11, 30), 300),                                     // week of 11-30: 300
            (new DateOnly(2026, 12, 7), 200), (new DateOnly(2026, 12, 9), 250),    // week of 12-07: 450
            (Monday14, 50));                                                       // week of 12-14: 50

        var top = log.TopWeeks(2, DayOfWeek.Monday);

        CollectionAssert.AreEqual(
            new[] { new WeekTotal(new DateOnly(2026, 12, 7), 450), new WeekTotal(new DateOnly(2026, 11, 30), 300) },
            top.ToArray());
    }

    [TestMethod]
    public void SomeIdleDays_LastFourDaysAsked_ListsEveryDayOldestFirstWithZeroForIdleOnes()
    {
        var log = LogWith((Sunday13, 70), (Wednesday16, 90));

        var days = log.LastDays(Wednesday16, 4);

        CollectionAssert.AreEqual(
            new[]
            {
                new DayTotal(Sunday13, 70),
                new DayTotal(Monday14, 0),
                new DayTotal(new DateOnly(2026, 12, 15), 0),
                new DayTotal(Wednesday16, 90),
            },
            days.ToArray());
    }

    [TestMethod]
    public void LogLoadedFromSavedDays_DistanceAdded_RevisionMovesOnFromZero()
    {
        var log = LogWith((Sunday13, 70));
        var loadedRevision = log.Revision;

        log.Add(Monday14, 1);

        Assert.AreEqual((0L, 1L), (loadedRevision, log.Revision));
    }

    private static OdometerLog LogWith(params (DateOnly Date, double Meters)[] days) =>
        new(days.Select(d => KeyValuePair.Create(d.Date, d.Meters)));
}
