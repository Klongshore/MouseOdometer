using Moq;

namespace MouseOdometer.Core.Tests;

/// <summary>A Moq-backed TimeProvider whose "now" the test can move forward.</summary>
internal sealed class TestClock
{
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.CreateCustomTimeZone(
        "Test Eastern", TimeSpan.FromHours(-5), "Test Eastern", "Test Eastern");

    private readonly Mock<TimeProvider> _mock = new();
    private DateTimeOffset _utcNow;

    public TestClock(DateTimeOffset localStart)
    {
        _utcNow = localStart.ToUniversalTime();
        _mock.Setup(t => t.GetUtcNow()).Returns(() => _utcNow);
        _mock.Setup(t => t.LocalTimeZone).Returns(Eastern);
    }

    /// <summary>A clock at the given wall-clock time in a fixed UTC-5 zone.</summary>
    public static TestClock AtLocal(int year, int month, int day, int hour, int minute = 0, int second = 0) =>
        new(new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.FromHours(-5)));

    public TimeProvider Provider => _mock.Object;

    public void Advance(TimeSpan by) => _utcNow += by;
}
