namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class JsonHeatmapStoreTests
{
    private static readonly PixelRect Small = new(-4, 0, 0, 2); // small enough for one cell per pixel: 4 × 2

    private string _folder = null!;
    private string _path = null!;

    [TestInitialize]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "heatmap-tests-" + Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_folder, "nested", "heatmap.json");
    }

    [TestCleanup]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [TestMethod]
    public void NoFileYet_Loaded_HasNoHeatmap()
    {
        Assert.IsNull(new JsonHeatmapStore(_path).Load());
    }

    [TestMethod]
    public void SavedHeatmap_LoadedByANewStore_ComesBackUnchanged()
    {
        var screen = ScreenHeat.Restore(Small, [0, 1.5, 0, 0, 0, 0, 0, 20.25])!;
        new JsonHeatmapStore(_path).Save(new HeatmapSnapshot(new DateOnly(2026, 12, 26), [screen]));

        var loaded = new JsonHeatmapStore(_path).Load()!;

        Assert.AreEqual((new DateOnly(2026, 12, 26), Small), (loaded.StartedOn, loaded.Screens.Single().Bounds));
        CollectionAssert.AreEqual(screen.Seconds.ToArray(), loaded.Screens.Single().Seconds.ToArray());
    }

    [TestMethod]
    [DataRow("""{ "Left": 0, "Top": 0, "Right": 4, "Bottom": 2, "Seconds": [1, 2, 3] }""", DisplayName = "Wrong number of cells")]
    [DataRow("""{ "Left": 4, "Top": 0, "Right": 0, "Bottom": 2, "Seconds": [1] }""", DisplayName = "Inside-out monitor")]
    [DataRow("""{ "Left": -2147483648, "Top": 0, "Right": 2147483647, "Bottom": 2, "Seconds": [1] }""", DisplayName = "Absurdly large monitor")]
    [DataRow("""{ "Left": 0, "Top": 0, "Right": 4, "Bottom": 2 }""", DisplayName = "No cells")]
    [DataRow("null", DisplayName = "Nothing at all")]
    public void FileWithOneBrokenMonitor_Loaded_KeepsTheGoodOne(string broken)
    {
        WriteFile($$"""
            { "Version": 1, "StartedOn": "2026-12-26", "Screens": [
              {{broken}},
              { "Left": -4, "Top": 0, "Right": 0, "Bottom": 2, "Seconds": [0, 1, 0, 0, 0, 0, 0, -5] } ] }
            """);

        var loaded = new JsonHeatmapStore(_path).Load()!;

        Assert.AreEqual((Small, 1.0), (loaded.Screens.Single().Bounds, loaded.Screens.Single().TotalSeconds));
    }

    [TestMethod]
    public void CorruptFile_Loaded_StartsFreshAndKeepsABackupOfTheBadFile()
    {
        WriteFile("{ this is not json");
        var clock = TestClock.AtLocal(2026, 12, 26, 9, 30, 5);

        var loaded = new JsonHeatmapStore(_path, clock.Provider).Load();

        Assert.IsNull(loaded);
        Assert.AreEqual("{ this is not json", File.ReadAllText(_path + ".bad-20261226-093005"));
    }

    private void WriteFile(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, text);
    }
}
