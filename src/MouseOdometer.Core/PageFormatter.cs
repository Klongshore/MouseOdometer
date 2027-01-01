using System.Globalization;

namespace MouseOdometer.Core;

/// <summary>Turns a number of scrolled pages into friendly text.</summary>
public static class PageFormatter
{
    private const double NovelPages = 300;

    public static string Format(double pages, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (!double.IsFinite(pages) || pages <= 0)
        {
            return "0 pages";
        }

        // One decimal while the count is small enough for it to matter.
        return string.Format(provider, Math.Round(pages, 1) < 10 ? "{0:N1} pages" : "{0:N0} pages", pages);
    }

    /// <summary>A light-hearted comparison, e.g. "about 25% of a 300-page novel".</summary>
    public static string Compare(double pages, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (!double.IsFinite(pages) || pages <= 0)
        {
            return "Nothing scrolled yet";
        }

        return pages >= NovelPages
            ? string.Format(provider, "about {0:N1} novels of {1:N0} pages", pages / NovelPages, NovelPages)
            : string.Format(provider, "about {0:P0} of a {1:N0}-page novel", pages / NovelPages, NovelPages);
    }
}
