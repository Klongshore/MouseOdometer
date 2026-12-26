using System.Globalization;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class DurationFormatterTests
{
    [TestMethod]
    [DataRow(0.0, "0 s")]
    [DataRow(0.4, "less than 1 s")]
    [DataRow(59.4, "59 s")]
    [DataRow(59.6, "1 min")]
    [DataRow(720.0, "12 min")]
    [DataRow(3599.0, "1 h 0 min")]
    [DataRow(11_520.0, "3 h 12 min")]
    [DataRow(4_500_000.0, "1,250 h 0 min")]
    [DataRow(double.NaN, "0 s")]
    public void Seconds_Formatted_UseTheUnitsPeopleSay(double seconds, string expected)
    {
        Assert.AreEqual(expected, DurationFormatter.Format(seconds, CultureInfo.InvariantCulture));
    }
}
