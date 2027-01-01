namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class ScrollOdometerTests
{
    private const int OneNotch = 120;
    private const int WindowsDefaultLines = 3;
    private const double Tolerance = 1e-9;
    private static readonly DateOnly Monday = new(2026, 12, 14);

    private TestClock _clock = null!;
    private DailyTally _pages = null!;
    private ScrollOdometer _scroll = null!;

    [TestInitialize]
    public void SetUp()
    {
        _clock = TestClock.AtLocal(2026, 12, 14, 10);
        _pages = new DailyTally();
        _scroll = new ScrollOdometer(_clock.Provider, _pages);
    }

    [TestMethod]
    public void ThreeLinesPerNotch_EighteenNotchesScrolled_RecordsOneFiftyFourLinePage()
    {
        Scroll(notches: 18, OneNotch);

        Assert.AreEqual(1, _pages.On(Monday), Tolerance);
    }

    [TestMethod]
    public void PageAlreadyScrolledDown_ScrolledBackUp_CountsBothWays()
    {
        Scroll(notches: 18, -OneNotch);

        Scroll(notches: 18, OneNotch);

        Assert.AreEqual(2, _pages.On(Monday), Tolerance);
    }

    [TestMethod]
    public void SmoothWheelOrTouchpad_ManyFractionsOfANotchScrolled_AddUpToWholePages()
    {
        Scroll(notches: 18 * 8, OneNotch / 8);

        Assert.AreEqual(1, _pages.On(Monday), Tolerance);
    }

    [TestMethod]
    [DataRow(6, 2.0, DisplayName = "Six lines per notch goes twice as far")]
    [DataRow(0, 0.0, DisplayName = "Wheel turned off in Windows doesn't scroll")]
    [DataRow(ScrollOdometer.WholeScreenPerNotch, 18.0, DisplayName = "One screen per notch counts as a page each")]
    public void WindowsWheelSettingChanged_EighteenNotchesScrolled_FollowsTheSetting(int linesPerNotch, double expectedPages)
    {
        for (var i = 0; i < 18; i++)
        {
            _scroll.RecordWheel(OneNotch, linesPerNotch);
        }

        Assert.AreEqual(expectedPages, _pages.On(Monday), Tolerance);
    }

    [TestMethod]
    public void TrackingPaused_WheelScrolled_AddsNothing()
    {
        _scroll.Paused = true;

        Scroll(notches: 18, OneNotch);

        Assert.AreEqual(0, _pages.On(Monday));
    }

    [TestMethod]
    public void MidnightPassed_WheelScrolled_CountsTowardTheNewDay()
    {
        _clock.Advance(TimeSpan.FromHours(14));

        Scroll(notches: 18, OneNotch);

        Assert.AreEqual((0.0, 1.0), (_pages.On(Monday), Math.Round(_pages.On(Monday.AddDays(1)), 9)));
    }

    private void Scroll(int notches, int delta)
    {
        for (var i = 0; i < notches; i++)
        {
            _scroll.RecordWheel(delta, WindowsDefaultLines);
        }
    }
}
