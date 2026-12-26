using System.Globalization;

namespace MouseOdometer.Core;

/// <summary>Turns seconds into friendly text: seconds, minutes, or hours and minutes.</summary>
public static class DurationFormatter
{
    public static string Format(double seconds, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (!double.IsFinite(seconds) || seconds <= 0)
        {
            return "0 s";
        }

        if (seconds < 0.5)
        {
            return "less than 1 s";
        }

        if (Math.Round(seconds) < 60)
        {
            return string.Format(provider, "{0:N0} s", seconds);
        }

        var minutes = (long)Math.Round(seconds / 60);
        return minutes < 60
            ? string.Format(provider, "{0:N0} min", minutes)
            : string.Format(provider, "{0:N0} h {1:N0} min", minutes / 60, minutes % 60);
    }
}
