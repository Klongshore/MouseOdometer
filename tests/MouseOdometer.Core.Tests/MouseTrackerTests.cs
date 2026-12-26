using Moq;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class MouseTrackerTests
{
    private static readonly PixelRect FullHd = new(0, 0, 1920, 1080);
    private static readonly DateOnly Saturday = new(2026, 12, 26);

    private TestClock _clock = null!;
    private MouseTracker _tracker = null!;

    [TestInitialize]
    public void SetUp()
    {
        _clock = TestClock.AtLocal(2026, 12, 26, 11);
        var display = new Mock<IDisplayInfo>();
        display.Setup(d => d.GetDisplayAt(It.IsAny<PixelPoint>())).Returns(new DisplayMetrics(FullHd, 96, 96));
        _tracker = new MouseTracker(
            new Odometer(display.Object, _clock.Provider, new OdometerLog()),
            new ScrollOdometer(_clock.Provider, new DailyTally()),
            new CursorHeatmap(display.Object, _clock.Provider));
    }

    [TestMethod]
    public void MouseInUse_MovedAndScrolled_FeedsAllThreeCounters()
    {
        MoveAndScroll();

        Assert.AreEqual((true, true, true), Counted());
    }

    [TestMethod]
    public void TrackingPaused_MovedAndScrolled_StopsAllThreeCounters()
    {
        _tracker.Paused = true;

        MoveAndScroll();

        Assert.AreEqual((false, false, false), Counted());
    }

    [TestMethod]
    public void TrackingPausedThenResumed_MovedAndScrolled_FeedsAllThreeCountersAgain()
    {
        _tracker.Paused = true;
        _tracker.Paused = false;

        MoveAndScroll();

        Assert.AreEqual((true, true, true), Counted());
    }

    [TestMethod]
    public void ReadingWithTheCursorStill_ScrolledEveryEightSeconds_KeepsWarmingTheSameSpot()
    {
        _tracker.RecordMove(new PixelPoint(45, 75));
        for (var i = 0; i < 5; i++)
        {
            _clock.Advance(TimeSpan.FromSeconds(8));
            _tracker.RecordWheel(new PixelPoint(45, 75), 120, 3);
        }

        Assert.AreEqual(40, _tracker.Heatmap.ScreenAt(FullHd).SecondsAt(1, 2), 1e-9);
    }

    [TestMethod]
    public void PositionForgotten_CursorTurnsUpElsewhere_NeitherDistanceNorTimeIsAdded()
    {
        _tracker.RecordMove(new PixelPoint(0, 0));
        _clock.Advance(TimeSpan.FromMilliseconds(500));
        _tracker.ForgetPosition();

        _tracker.RecordMove(new PixelPoint(960, 0));

        Assert.AreEqual((false, false, false), Counted());
    }

    private void MoveAndScroll()
    {
        _tracker.RecordMove(new PixelPoint(0, 0));
        _clock.Advance(TimeSpan.FromMilliseconds(500));
        _tracker.RecordMove(new PixelPoint(96, 0));
        _tracker.RecordWheel(new PixelPoint(96, 0), 120, 3);
    }

    private (bool Distance, bool Pages, bool Time) Counted() => (
        _tracker.Odometer.Log.DistanceOn(Saturday) > 0,
        _tracker.Scroll.Pages.On(Saturday) > 0,
        _tracker.Heatmap.TotalSeconds > 0);
}
