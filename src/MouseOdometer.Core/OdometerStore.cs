namespace MouseOdometer.Core;

/// <summary>The totals and settings the app keeps between runs. The heatmap is kept apart, in <see cref="HeatmapSnapshot"/>.</summary>
public sealed record OdometerSnapshot(
    DistanceUnit Unit,
    IReadOnlyDictionary<DateOnly, double> DailyMeters,
    TripState? Trip = null,
    IReadOnlyDictionary<DateOnly, double>? DailyPages = null)
{
    public static OdometerSnapshot Empty { get; } = new(DistanceUnit.Miles, new Dictionary<DateOnly, double>());
}

public interface IOdometerStore
{
    OdometerSnapshot Load();

    void Save(OdometerSnapshot snapshot);
}

/// <summary>Saves to one small JSON file.</summary>
public sealed class JsonOdometerStore : IOdometerStore
{
    private readonly string _path;
    private readonly TimeProvider _time;

    public JsonOdometerStore(string path, TimeProvider? time = null)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _time = time ?? TimeProvider.System;
    }

    public string FilePath => _path;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MouseOdometer",
        "odometer.json");

    public OdometerSnapshot Load()
    {
        if (JsonFile.Read<FileDto>(_path, _time) is not { } dto)
        {
            return OdometerSnapshot.Empty;
        }

        TripState? trip = null;
        if (dto.Trip is { RouteId: { Length: > 0 } routeId } t
            && double.IsFinite(t.MetersAtStart) && t.MetersAtStart >= 0
            && JsonFile.TryParseDate(t.StartedOn, out var started))
        {
            trip = new TripState(routeId, t.MetersAtStart, started);
        }

        return new OdometerSnapshot(dto.Unit, ReadDays(dto.DailyMeters), trip, ReadDays(dto.DailyPages));
    }

    public void Save(OdometerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var dto = new FileDto
        {
            Version = 1,
            Unit = snapshot.Unit,
            DailyMeters = WriteDays(snapshot.DailyMeters),
            DailyPages = snapshot.DailyPages is { Count: > 0 } pages ? WriteDays(pages) : null,
            Trip = snapshot.Trip is { } trip
                ? new TripDto
                {
                    RouteId = trip.RouteId,
                    MetersAtStart = Math.Round(trip.MetersAtStart, 4),
                    StartedOn = JsonFile.DateKey(trip.StartedOn),
                }
                : null,
        };
        JsonFile.Write(_path, dto, indented: true);
    }

    private static Dictionary<DateOnly, double> ReadDays(Dictionary<string, double>? saved)
    {
        var days = new Dictionary<DateOnly, double>();
        foreach (var (key, amount) in saved ?? new())
        {
            if (JsonFile.TryParseDate(key, out var date) && double.IsFinite(amount) && amount > 0)
            {
                days[date] = amount;
            }
        }

        return days;
    }

    private static Dictionary<string, double> WriteDays(IReadOnlyDictionary<DateOnly, double> days) => days
        .OrderBy(d => d.Key)
        .ToDictionary(d => JsonFile.DateKey(d.Key), d => Math.Round(d.Value, 4));

    private sealed class FileDto
    {
        public int Version { get; set; }

        public DistanceUnit Unit { get; set; }

        /// <summary>Metres travelled per local day, keyed yyyy-MM-dd.</summary>
        public Dictionary<string, double>? DailyMeters { get; set; }

        /// <summary>Pages scrolled per local day, keyed yyyy-MM-dd. Missing in files from before scrolling was counted.</summary>
        public Dictionary<string, double>? DailyPages { get; set; }

        /// <summary>The current virtual road trip, if one has started.</summary>
        public TripDto? Trip { get; set; }
    }

    private sealed class TripDto
    {
        public string? RouteId { get; set; }

        /// <summary>The all-time odometer reading, in metres, when this trip began.</summary>
        public double MetersAtStart { get; set; }

        public string? StartedOn { get; set; }
    }
}
