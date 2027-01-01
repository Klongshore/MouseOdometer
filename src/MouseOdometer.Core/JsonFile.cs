using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MouseOdometer.Core;

/// <summary>
/// Reads and writes one JSON file. Writes go to a temp file first and then replace the real one,
/// so a crash mid-write never leaves a half-written file. A file that can't be read is kept
/// beside it as a ".bad-…" copy rather than overwritten.
/// </summary>
internal static class JsonFile
{
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly JsonSerializerOptions Indented = OptionsWith(writeIndented: true);
    private static readonly JsonSerializerOptions Compact = OptionsWith(writeIndented: false);

    /// <summary>The file's contents, or null if there is no file or it can't be understood.</summary>
    public static T? Read<T>(string path, TimeProvider time)
        where T : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Indented)
                ?? throw new JsonException("Empty file");
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            var stamp = time.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            File.Copy(path, $"{path}.bad-{stamp}", overwrite: true);
            return null;
        }
    }

    public static void Write<T>(string path, T contents, bool indented)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(contents, indented ? Indented : Compact));
        File.Move(temp, path, overwrite: true);
    }

    public static string DateKey(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static JsonSerializerOptions OptionsWith(bool writeIndented) => new()
    {
        WriteIndented = writeIndented,
        Converters = { new JsonStringEnumConverter() },
    };
}
