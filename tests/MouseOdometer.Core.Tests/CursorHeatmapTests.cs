using Moq;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class CursorHeatmapTests
{
    private const double Tolerance = 1e-9;
    private static readonly PixelRect FullHd = new(0, 0, 1920, 1080);        // 64 × 36 cells of 30 px
    private static readonly PixelRect TallOnTheLeft = new(-1080, 0, 0, 1920); // 36 × 64 cells of 30 px

    private TestClock _clock = null!;
    private CursorHeatmap _heatmap = null!;

    [TestInitialize]
    public void SetUp()
    {
        _clock = TestClock.AtLocal(2026, 12, 26, 11);
        _heatmap = NewHeatmap();
    }

    [TestMethod]
    public void CursorRestingInOnePlace_MovedAway_CreditsThePlaceItRested()
    {
        RestAt(45, 75, seconds: 4);

        MoveTo(1000, 1000);

        var screen = _heatmap.ScreenAt(FullHd);
        Assert.AreEqual((4.0, 4.0), (screen.SecondsAt(column: 1, row: 2), _heatmap.TotalSeconds));
    }

    [TestMethod]
    public void CursorCrossingTheScreen_StepsRecorded_SplitTheTimeAlongThePath()
    {
        for (var x = 0; x < 120; x += 30)
        {
            RestAt(x, 0, seconds: 0.5);
        }

        MoveTo(120, 0);

        var screen = _heatmap.ScreenAt(FullHd);
        CollectionAssert.AreEqual(
            new[] { 0.5, 0.5, 0.5, 0.5, 0 },
            Enumerable.Range(0, 5).Select(column => screen.SecondsAt(column, 0)).ToArray());
    }

    [TestMethod]
    public void CursorParkedForAnHour_MovedAgain_CountsOnlyTheFirstTenSeconds()
    {
        RestAt(45, 75, seconds: 3600);

        MoveTo(1000, 1000);

        Assert.AreEqual(10, _heatmap.TotalSeconds, Tolerance);
    }

    [TestMethod]
    public void ClockSetBack_CursorMoved_AddsNothing()
    {
        RestAt(45, 75, seconds: -3600);

        MoveTo(1000, 1000);

        Assert.AreEqual(0, _heatmap.TotalSeconds);
    }

    [TestMethod]
    public void PositionForgotten_CursorTurnsUpElsewhere_AddsNothing()
    {
        RestAt(45, 75, seconds: 4);
        _heatmap.ForgetPosition();

        MoveTo(1000, 1000);

        Assert.AreEqual(0, _heatmap.TotalSeconds);
    }

    [TestMethod]
    public void TrackingPausedThenResumed_CursorMoves_LeavesOutThePausedTime()
    {
        RestAt(45, 75, seconds: 1);
        _heatmap.Paused = true;
        RestAt(45, 75, seconds: 5);
        _heatmap.Paused = false;

        MoveTo(1000, 1000);

        Assert.AreEqual(0, _heatmap.TotalSeconds);
    }

    [TestMethod]
    public void CursorPushedPastTheCorner_Rested_CountsInTheCornerCell()
    {
        RestAt(5000, 5000, seconds: 2);

        MoveTo(0, 0);

        Assert.AreEqual(2, _heatmap.ScreenAt(FullHd).SecondsAt(63, 35), Tolerance);
    }

    [TestMethod]
    public void TwoMonitors_CursorRestsOnEach_KeepsAMapForEach()
    {
        RestAt(-1080, 0, seconds: 3);
        RestAt(0, 0, seconds: 1);

        MoveTo(0, 0);

        Assert.AreEqual(
            (3.0, 1.0),
            (_heatmap.ScreenAt(TallOnTheLeft).SecondsAt(0, 0), _heatmap.ScreenAt(FullHd).SecondsAt(0, 0)));
    }

    [TestMethod]
    [DataRow(1920, 1080, 64, 36)]
    [DataRow(1080, 1920, 36, 64)]
    [DataRow(3440, 1440, 64, 27)]
    [DataRow(10, 5, 10, 5, DisplayName = "Never more cells than pixels")]
    public void MonitorShape_MapAsked_HasRoughlySquareCells(int width, int height, int columns, int rows)
    {
        var screen = _heatmap.ScreenAt(new PixelRect(0, 0, width, height));

        Assert.AreEqual((columns, rows), (screen.Columns, screen.Rows));
    }

    [TestMethod]
    public void MonitorWithUnknownSize_CursorRests_IsLeftOut()
    {
        var display = new Mock<IDisplayInfo>();
        display.Setup(d => d.GetDisplayAt(It.IsAny<PixelPoint>())).Returns(new DisplayMetrics(default, 96, 96));
        _heatmap = new CursorHeatmap(display.Object, _clock.Provider);
        RestAt(45, 75, seconds: 4);

        MoveTo(1000, 1000);

        Assert.AreEqual((0.0, 0), (_heatmap.TotalSeconds, _heatmap.Snapshot().Screens.Count));
    }

    [TestMethod]
    public void HeatmapWithTime_ReopenedFromItsSnapshot_CarriesOnCounting()
    {
        RestAt(45, 75, seconds: 4);
        MoveTo(45, 75);
        _clock.Advance(TimeSpan.FromDays(2));

        _heatmap = NewHeatmap(_heatmap.Snapshot());
        RestAt(45, 75, seconds: 1);
        MoveTo(45, 75);

        Assert.AreEqual((new DateOnly(2026, 12, 26), 5.0), (_heatmap.StartedOn, _heatmap.ScreenAt(FullHd).SecondsAt(1, 2)));
    }

    [TestMethod]
    public void HeatmapReopened_TimeAdded_RevisionMovesOnFromZero()
    {
        RestAt(45, 75, seconds: 4);
        MoveTo(45, 75);
        _heatmap = NewHeatmap(_heatmap.Snapshot());
        var loadedRevision = _heatmap.Revision;
        RestAt(45, 75, seconds: 1);

        MoveTo(45, 75);

        Assert.AreEqual((0L, 1L), (loadedRevision, _heatmap.Revision));
    }

    [TestMethod]
    [DataRow(0.0, 0.0)]
    [DataRow(1.0, 0.1)]
    [DataRow(125.0, 0.5)]
    [DataRow(1000.0, 1.0)]
    public void SecondsInACell_ShadedAgainstTheBusiestCell_BrightenQuicklyAtFirst(double seconds, double expected)
    {
        Assert.AreEqual(expected, HeatScale.Level(seconds, busiest: 1000), Tolerance);
    }

    [TestMethod]
    public void NothingRecorded_Shaded_IsBlank()
    {
        Assert.AreEqual(0, HeatScale.Level(0, busiest: 0));
    }

    private CursorHeatmap NewHeatmap(HeatmapSnapshot? saved = null)
    {
        var display = new Mock<IDisplayInfo>();
        display.Setup(d => d.GetDisplayAt(It.IsAny<PixelPoint>()))
            .Returns((PixelPoint p) => new DisplayMetrics(p.X < 0 ? TallOnTheLeft : FullHd, 96, 96));
        return new CursorHeatmap(display.Object, _clock.Provider, saved);
    }

    private void MoveTo(int x, int y) => _heatmap.RecordPosition(new PixelPoint(x, y));

    private void RestAt(int x, int y, double seconds)
    {
        MoveTo(x, y);
        _clock.Advance(TimeSpan.FromSeconds(seconds));
    }
}
