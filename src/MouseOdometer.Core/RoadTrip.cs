namespace MouseOdometer.Core;

public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    private const double EarthRadiusMeters = 6_371_008.8;

    /// <summary>Great-circle distance in metres (haversine).</summary>
    public double DistanceTo(GeoPoint other)
    {
        static double Rad(double deg) => deg * Math.PI / 180;
        var dLat = Rad(other.Latitude - Latitude);
        var dLon = Rad(other.Longitude - Longitude);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(Latitude)) * Math.Cos(Rad(other.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusMeters * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    public static GeoPoint Lerp(GeoPoint from, GeoPoint to, double fraction) => new(
        from.Latitude + (to.Latitude - from.Latitude) * fraction,
        from.Longitude + (to.Longitude - from.Longitude) * fraction);
}

/// <summary>A stop on a route and how far along the route it is.</summary>
public sealed record Waypoint(string Name, GeoPoint Location, double MetersFromStart);

/// <summary>A real-world route, with its landmarks in travel order.</summary>
public sealed record Route(string Id, string Name, string Description, IReadOnlyList<Waypoint> Waypoints)
{
    public double LengthMeters => Waypoints[^1].MetersFromStart;

    /// <summary>
    /// Builds a route from landmarks in order. Distances between landmarks are straight lines on the
    /// globe, either stretched by <paramref name="roadFactor"/> (roads wind; city grids add corners)
    /// or, with <paramref name="knownLengthMeters"/>, scaled so the whole route matches its published length.
    /// </summary>
    public static Route Build(
        string id, string name, string description, double roadFactor, double? knownLengthMeters,
        params (string Name, double Latitude, double Longitude)[] stops)
    {
        if (stops.Length < 2)
        {
            throw new ArgumentException("A route needs at least two stops.", nameof(stops));
        }

        var points = stops.Select(s => new GeoPoint(s.Latitude, s.Longitude)).ToArray();
        var cumulative = new double[points.Length];
        for (var i = 1; i < points.Length; i++)
        {
            cumulative[i] = cumulative[i - 1] + points[i - 1].DistanceTo(points[i]);
        }

        var scale = knownLengthMeters is { } known ? known / cumulative[^1] : roadFactor;
        var waypoints = stops.Select((s, i) => new Waypoint(s.Name, points[i], cumulative[i] * scale)).ToList();
        return new Route(id, name, description, waypoints);
    }
}

/// <summary>Which route you're on, the all-time odometer reading when you set off, and the day you did.</summary>
public sealed record TripState(string RouteId, double MetersAtStart, DateOnly StartedOn);

/// <summary>Where you are on a route.</summary>
/// <param name="ReachedCount">How many waypoints you've reached, counting the start.</param>
public readonly record struct TripProgress(
    Route Route, double MetersTraveled, int ReachedCount, GeoPoint Position)
{
    public bool Finished => ReachedCount >= Route.Waypoints.Count;

    public double Fraction => Math.Clamp(MetersTraveled / Route.LengthMeters, 0, 1);

    public Waypoint? NextWaypoint => Finished ? null : Route.Waypoints[ReachedCount];

    public Waypoint LastReached => Route.Waypoints[Math.Max(0, ReachedCount - 1)];

    public double MetersToNext => NextWaypoint is { } next ? next.MetersFromStart - MetersTraveled : 0;
}

public readonly record struct MilestoneStatus(Waypoint Waypoint, DateOnly? ReachedOn);

/// <summary>Turns odometer distance into progress along a route.</summary>
public static class RoadTrip
{
    public static double MetersTraveled(TripState trip, OdometerLog log) =>
        Math.Max(0, log.TotalMeters - trip.MetersAtStart);

    public static TripProgress Progress(Route route, double metersTraveled)
    {
        var traveled = Math.Max(0, metersTraveled);
        var waypoints = route.Waypoints;
        var reached = waypoints.Count(w => w.MetersFromStart <= traveled);

        GeoPoint position;
        if (reached >= waypoints.Count)
        {
            position = waypoints[^1].Location;
        }
        else
        {
            var from = waypoints[reached - 1];
            var to = waypoints[reached];
            var leg = to.MetersFromStart - from.MetersFromStart;
            var fraction = leg > 0 ? (traveled - from.MetersFromStart) / leg : 0;
            position = GeoPoint.Lerp(from.Location, to.Location, fraction);
        }

        return new TripProgress(route, traveled, reached, position);
    }

    /// <summary>Every waypoint, with the day you got there if you have.</summary>
    public static IReadOnlyList<MilestoneStatus> Milestones(Route route, TripState trip, OdometerLog log)
    {
        var days = log.Snapshot().OrderBy(d => d.Key).ToList();
        var result = new List<MilestoneStatus>(route.Waypoints.Count);
        var dayIndex = 0;
        var odometer = 0.0;
        foreach (var waypoint in route.Waypoints)
        {
            var target = trip.MetersAtStart + waypoint.MetersFromStart;
            while (dayIndex < days.Count && odometer + days[dayIndex].Value < target)
            {
                odometer += days[dayIndex].Value;
                dayIndex++;
            }

            DateOnly? reachedOn = waypoint.MetersFromStart <= 0
                ? trip.StartedOn
                : dayIndex < days.Count ? days[dayIndex].Key : null;

            result.Add(new MilestoneStatus(waypoint, reachedOn));
        }

        return result;
    }

    /// <summary>
    /// When you'll arrive if you keep up your average over the last <paramref name="windowDays"/> days
    /// (idle days count as zero). None if you haven't moved lately or you've already arrived.
    /// </summary>
    public static DateOnly? EstimatedArrival(TripProgress progress, OdometerLog log, DateOnly today, int windowDays = 14)
    {
        if (progress.Finished)
        {
            return null;
        }

        var perDay = log.LastDays(today, windowDays).Sum(d => d.Meters) / windowDays;
        if (perDay <= 0)
        {
            return null;
        }

        var remaining = progress.Route.LengthMeters - progress.MetersTraveled;
        var days = Math.Ceiling(remaining / perDay);
        return days > 365 * 200 ? null : today.AddDays((int)days);
    }
}
