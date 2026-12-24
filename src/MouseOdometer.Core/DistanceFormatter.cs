using System.Globalization;

namespace MouseOdometer.Core;

/// <summary>Turns metres into friendly text: feet or miles, metres or kilometres.</summary>
public static class DistanceFormatter
{
    public const double MetersPerMile = 1609.344;
    public const double MetersPerFoot = 0.3048;
    public const double MetersPerInch = 0.0254;

    /// <summary>Below this many miles (or km), the smaller unit (feet or metres) reads better.</summary>
    private const double SmallUnitThreshold = 0.1;

    public static string Format(double meters, DistanceUnit unit, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        if (!double.IsFinite(meters) || meters < 0)
        {
            meters = 0;
        }

        return unit switch
        {
            DistanceUnit.Kilometers => meters < SmallUnitThreshold * 1000
                ? string.Format(provider, "{0:N0} m", meters)
                : string.Format(provider, "{0:N2} km", meters / 1000),
            _ => meters < SmallUnitThreshold * MetersPerMile
                ? string.Format(provider, "{0:N0} ft", meters / MetersPerFoot)
                : string.Format(provider, "{0:N2} mi", meters / MetersPerMile),
        };
    }

    /// <summary>A light-hearted comparison, e.g. "about 3.4 football fields".</summary>
    public static string Compare(double meters, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        const double FootballField = 91.44;     // 100 yards, goal line to goal line
        const double RunningTrackLap = 400.0;
        const double Marathon = 42_195.0;

        if (!double.IsFinite(meters) || meters <= 0)
        {
            return "Not a single step yet";
        }

        if (meters >= Marathon)
        {
            return string.Format(provider, "about {0:N2} marathons", meters / Marathon);
        }

        if (meters >= RunningTrackLap)
        {
            return string.Format(provider, "about {0:N1} laps of a running track", meters / RunningTrackLap);
        }

        return string.Format(provider, "about {0:N1} football fields", meters / FootballField);
    }
}
