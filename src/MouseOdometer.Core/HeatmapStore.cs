namespace MouseOdometer.Core;

public interface IHeatmapStore
{
    /// <summary>The saved heatmap, or null if there isn't one yet.</summary>
    HeatmapSnapshot? Load();

    void Save(HeatmapSnapshot snapshot);
}

/// <summary>Saves the heatmap to its own JSON file, apart from the distance totals.</summary>
public sealed class JsonHeatmapStore : IHeatmapStore
{
    private readonly string _path;
    private readonly TimeProvider _time;

    public JsonHeatmapStore(string path, TimeProvider? time = null)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _time = time ?? TimeProvider.System;
    }

    public static string DefaultPath => Path.Combine(
        Path.GetDirectoryName(JsonOdometerStore.DefaultPath)!, "heatmap.json");

    public HeatmapSnapshot? Load()
    {
        if (JsonFile.Read<FileDto>(_path, _time) is not { } dto || !JsonFile.TryParseDate(dto.StartedOn, out var started))
        {
            return null;
        }

        var screens = (dto.Screens ?? [])
            .Select(s => s is { Seconds: { } seconds }
                ? ScreenHeat.Restore(new PixelRect(s.Left, s.Top, s.Right, s.Bottom), seconds)
                : null)
            .OfType<ScreenHeat>()
            .ToList();
        return new HeatmapSnapshot(started, screens);
    }

    public void Save(HeatmapSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var dto = new FileDto
        {
            Version = 1,
            StartedOn = JsonFile.DateKey(snapshot.StartedOn),
            Screens = snapshot.Screens.Select(s => (ScreenDto?)new ScreenDto
            {
                Left = s.Bounds.Left,
                Top = s.Bounds.Top,
                Right = s.Bounds.Right,
                Bottom = s.Bounds.Bottom,
                Seconds = s.Seconds.Select(x => Math.Round(x, 2)).ToArray(),
            }).ToList(),
        };
        JsonFile.Write(_path, dto, indented: false); // thousands of numbers, so one line keeps it small
    }

    private sealed class FileDto
    {
        public int Version { get; set; }

        public string? StartedOn { get; set; }

        public List<ScreenDto?>? Screens { get; set; }
    }

    private sealed class ScreenDto
    {
        public int Left { get; set; }

        public int Top { get; set; }

        public int Right { get; set; }

        public int Bottom { get; set; }

        /// <summary>Seconds in each grid cell, row by row from the top left.</summary>
        public double[]? Seconds { get; set; }
    }
}
