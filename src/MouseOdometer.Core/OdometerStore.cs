using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MouseOdometer.Core;

/// <summary>Everything the app keeps between runs.</summary>
public sealed record OdometerSnapshot(
    DistanceUnit Unit, IReadOnlyDictionary<DateOnly, double> DailyMeters, TripState? Trip = null)
{
    public static OdometerSnapshot Empty { get; } = new(DistanceUnit.Miles, new Dictionary<DateOnly, double>());
}

public interface IOdometerStore
{
    OdometerSnapshot Load();

    void Save(OdometerSnapshot snapshot);
}

/// <summary>
/// Saves to one small JSON file. Writes go to a temp file first and then replace the real one,
/// so a crash mid-write never leaves a half-written file. A file that can't be read is kept
/// beside it as a ".bad-…" copy rather than overwritten.
/// </summary>
public sealed class JsonOdometerStore : IOdometerStore
{
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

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
        if (!File.Exists(_path))
        {
            return OdometerSnapshot.Empty;
        }

        try
        {
            var dto = JsonSerializer.Deserialize<FileDto>(File.ReadAllText(_path), Options)
                ?? throw new JsonException("Empty file");
            var days = new Dictionary<DateOnly, double>();
            foreach (var (key, meters) in dto.DailyMeters ?? new())
            {
                if (DateOnly.TryParseExact(key, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    && double.IsFinite(meters) && meters > 0)
                {
                    days[date] = meters;
                }
            }

            TripState? trip = null;
            if (dto.Trip is { RouteId: { Length: > 0 } routeId } t
                && double.IsFinite(t.MetersAtStart) && t.MetersAtStart >= 0
                && DateOnly.TryParseExact(t.StartedOn, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var started))
            {
                trip = new TripState(routeId, t.MetersAtStart, started);
            }

            return new OdometerSnapshot(dto.Unit, days, trip);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            var stamp = _time.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            File.Copy(_path, $"{_path}.bad-{stamp}", overwrite: true);
            return OdometerSnapshot.Empty;
        }
    }

    public void Save(OdometerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);

        var dto = new FileDto
        {
            Version = 1,
            Unit = snapshot.Unit,
            DailyMeters = snapshot.DailyMeters
                .OrderBy(d => d.Key)
                .ToDictionary(d => d.Key.ToString(DateFormat, CultureInfo.InvariantCulture), d => Math.Round(d.Value, 4)),
            Trip = snapshot.Trip is { } trip
                ? new TripDto
                {
                    RouteId = trip.RouteId,
                    MetersAtStart = Math.Round(trip.MetersAtStart, 4),
                    StartedOn = trip.StartedOn.ToString(DateFormat, CultureInfo.InvariantCulture),
                }
                : null,
        };

        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(dto, Options));
        File.Move(temp, _path, overwrite: true);
    }

    private sealed class FileDto
    {
        public int Version { get; set; }

        public DistanceUnit Unit { get; set; }

        /// <summary>Metres travelled per local day, keyed yyyy-MM-dd.</summary>
        public Dictionary<string, double>? DailyMeters { get; set; }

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
