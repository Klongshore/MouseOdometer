using Moq;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class OdometerTests
{
    private static readonly PixelRect FullHd = new(0, 0, 1920, 1080);
    private static readonly DateOnly Monday = new(2026, 12, 14);
    private const double OneInchInMeters = 0.0254;
    private const double Tolerance = 1e-9;

    private TestClock _clock = null!;
    private Mock<IDisplayInfo> _display = null!;
    private OdometerLog _log = null!;
    private Odometer _odometer = null!;

    [TestInitialize]
    public void SetUp()
    {
        _clock = TestClock.AtLocal(2026, 12, 14, 10);
        _display = new Mock<IDisplayInfo>();
        UseDisplay(FullHd, dpiX: 96, dpiY: 96);
        _log = new OdometerLog();
        _odometer = new Odometer(_display.Object, _clock.Provider, _log);
    }

    [TestMethod]
    public void FreshOdometer_FirstPositionRecorded_AddsNoDistance()
    {
        _odometer.RecordMove(new PixelPoint(500, 500));

        Assert.AreEqual(0, _log.DistanceOn(Monday));
    }

    [TestMethod]
    public void NinetySixDpiScreen_CursorMovesNinetySixPixelsRight_RecordsOneInch()
    {
        MoveThrough((100, 100), (196, 100));

        Assert.AreEqual(OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void HundredDpiScreen_CursorMovesThreeHundredAcrossAndFourHundredDown_RecordsFiveInchStraightLine()
    {
        UseDisplay(FullHd, dpiX: 100, dpiY: 100);

        MoveThrough((0, 0), (300, 400));

        Assert.AreEqual(5 * OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void ScreenWithDifferentHorizontalAndVerticalDpi_DiagonalMove_ScalesEachAxisOnItsOwn()
    {
        // 300 px at 100 dpi = 3 in across; 800 px at 200 dpi = 4 in down; straight line = 5 in.
        UseDisplay(FullHd, dpiX: 100, dpiY: 200);

        MoveThrough((0, 0), (300, 800));

        Assert.AreEqual(5 * OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void SeveralSmallMoves_Recorded_AddUpAlongThePath()
    {
        MoveThrough((0, 0), (96, 0), (96, 96), (0, 96));

        Assert.AreEqual(3 * OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void MouseKeepsPushingPastScreenEdge_Recorded_CountsOnlyTravelUpToTheEdge()
    {
        // The cursor stops at x = 1919 however far the mouse is pushed.
        MoveThrough((1823, 500), (1919, 500), (2500, 500), (3000, 500));

        Assert.AreEqual(OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void ScreenReportsImpossibleDpi_CursorMoves_FallsBackToNinetySixDpi()
    {
        UseDisplay(FullHd, dpiX: 0, dpiY: double.NaN);

        MoveThrough((0, 0), (96, 0));

        Assert.AreEqual(OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void PositionForgotten_NextMove_AddsNoDistance()
    {
        _odometer.RecordMove(new PixelPoint(0, 0));
        _odometer.ForgetPosition();

        _odometer.RecordMove(new PixelPoint(960, 0));

        Assert.AreEqual(0, _log.DistanceOn(Monday));
    }

    [TestMethod]
    public void TrackingPaused_CursorMoves_AddsNoDistance()
    {
        _odometer.RecordMove(new PixelPoint(0, 0));
        _odometer.Paused = true;

        _odometer.RecordMove(new PixelPoint(960, 0));

        Assert.AreEqual(0, _log.DistanceOn(Monday));
    }

    [TestMethod]
    public void TrackingResumedAfterCursorMovedWhilePaused_NextMove_CountsOnlyFromWhereItResumed()
    {
        _odometer.RecordMove(new PixelPoint(0, 0));
        _odometer.Paused = true;
        _odometer.RecordMove(new PixelPoint(960, 0));
        _odometer.Paused = false;

        MoveThrough((1000, 0), (1096, 0));

        Assert.AreEqual(OneInchInMeters, _log.DistanceOn(Monday), Tolerance);
    }

    [TestMethod]
    public void CursorTurnsUpElsewhereAfterLongSilence_Recorded_StartsFreshWithoutAJump()
    {
        _odometer.RecordMove(new PixelPoint(0, 0));
        _clock.Advance(TimeSpan.FromSeconds(5));

        _odometer.RecordMove(new PixelPoint(1500, 900));

        Assert.AreEqual(0, _log.DistanceOn(Monday));
    }

    [TestMethod]
    public void MovementJustAfterMidnight_Recorded_CountsTowardTheNewDay()
    {
        _clock = new TestClock(new DateTimeOffset(2026, 12, 14, 23, 59, 59, 800, TimeSpan.FromHours(-5)));
        _odometer = new Odometer(_display.Object, _clock.Provider, _log);
        _odometer.RecordMove(new PixelPoint(0, 0));
        _clock.Advance(TimeSpan.FromMilliseconds(500));

        _odometer.RecordMove(new PixelPoint(96, 0));

        Assert.AreEqual(OneInchInMeters, _log.DistanceOn(Monday.AddDays(1)), Tolerance);
    }

    private void UseDisplay(PixelRect bounds, double dpiX, double dpiY) =>
        _display.Setup(d => d.GetDisplayAt(It.IsAny<PixelPoint>()))
            .Returns(new DisplayMetrics(bounds, dpiX, dpiY));

    private void MoveThrough(params (int X, int Y)[] points)
    {
        foreach (var (x, y) in points)
        {
            _odometer.RecordMove(new PixelPoint(x, y));
            _clock.Advance(TimeSpan.FromMilliseconds(8));
        }
    }
}
