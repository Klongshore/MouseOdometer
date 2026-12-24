using System.Globalization;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class DistanceFormatterTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

    [TestMethod]
    [DataRow(0.0, "0 ft")]
    [DataRow(30.48, "100 ft")]
    [DataRow(160.0, "525 ft")]
    [DataRow(1609.344, "1.00 mi")]
    [DataRow(4023.36, "2.50 mi")]
    [DataRow(16093.44, "10.00 mi")]
    public void DistanceInMeters_FormattedAsMiles_UsesFeetBelowATenthOfAMile(double meters, string expected)
    {
        Assert.AreEqual(expected, DistanceFormatter.Format(meters, DistanceUnit.Miles, English));
    }

    [TestMethod]
    [DataRow(0.0, "0 m")]
    [DataRow(42.4, "42 m")]
    [DataRow(100.0, "0.10 km")]
    [DataRow(1500.0, "1.50 km")]
    public void DistanceInMeters_FormattedAsKilometers_UsesMetersBelowATenthOfAKilometer(double meters, string expected)
    {
        Assert.AreEqual(expected, DistanceFormatter.Format(meters, DistanceUnit.Kilometers, English));
    }

    [TestMethod]
    public void NegativeDistance_Formatted_ShowsZero()
    {
        Assert.AreEqual("0 ft", DistanceFormatter.Format(-5, DistanceUnit.Miles, English));
    }

    [TestMethod]
    [DataRow(0.0, "Not a single step yet")]
    [DataRow(182.88, "about 2.0 football fields")]
    [DataRow(1000.0, "about 2.5 laps of a running track")]
    [DataRow(84390.0, "about 2.00 marathons")]
    public void DistanceInMeters_Compared_PicksAFittingYardstick(double meters, string expected)
    {
        Assert.AreEqual(expected, DistanceFormatter.Compare(meters, English));
    }
}
