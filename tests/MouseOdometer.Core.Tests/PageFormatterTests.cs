using System.Globalization;

namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class PageFormatterTests
{
    [TestMethod]
    [DataRow(0.0, "0 pages")]
    [DataRow(0.04, "0.0 pages")]
    [DataRow(3.44, "3.4 pages")]
    [DataRow(9.97, "10 pages")]
    [DataRow(1234.4, "1,234 pages")]
    [DataRow(double.NaN, "0 pages")]
    public void PageCount_Formatted_ReadsNaturally(double pages, string expected)
    {
        Assert.AreEqual(expected, PageFormatter.Format(pages, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    [DataRow(0.0, "Nothing scrolled yet")]
    [DataRow(75.0, "about 25% of a 300-page novel")]
    [DataRow(750.0, "about 2.5 novels of 300 pages")]
    public void PageCount_Compared_IsMeasuredInNovels(double pages, string expected)
    {
        Assert.AreEqual(expected, PageFormatter.Compare(pages, CultureInfo.InvariantCulture).Replace(" %", "%"));
    }
}
