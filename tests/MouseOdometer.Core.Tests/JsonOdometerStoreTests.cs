namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class JsonOdometerStoreTests
{
    private string _folder = null!;
    private string _path = null!;

    [TestInitialize]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "odometer-tests-" + Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_folder, "nested", "odometer.json");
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
    public void NoFileYet_Loaded_StartsEmptyInMiles()
    {
        var snapshot = new JsonOdometerStore(_path).Load();

        Assert.AreEqual((DistanceUnit.Miles, 0), (snapshot.Unit, snapshot.DailyMeters.Count));
    }

    [TestMethod]
    public void SavedDaysAndUnit_LoadedByANewStore_ComeBackUnchanged()
    {
        var days = new Dictionary<DateOnly, double>
        {
            [new DateOnly(2026, 12, 13)] = 1234.5678,
            [new DateOnly(2026, 12, 14)] = 42.25,
        };
        new JsonOdometerStore(_path).Save(new OdometerSnapshot(DistanceUnit.Kilometers, days));

        var loaded = new JsonOdometerStore(_path).Load();

        Assert.AreEqual(DistanceUnit.Kilometers, loaded.Unit);
        CollectionAssert.AreEquivalent(days.ToList(), loaded.DailyMeters.ToList());
    }

    [TestMethod]
    public void SavedRoadTrip_LoadedByANewStore_ComesBackUnchanged()
    {
        var trip = new TripState("route-66", 1234.5, new DateOnly(2026, 12, 14));
        new JsonOdometerStore(_path).Save(new OdometerSnapshot(DistanceUnit.Miles, new Dictionary<DateOnly, double>(), trip));

        Assert.AreEqual(trip, new JsonOdometerStore(_path).Load().Trip);
    }

    [TestMethod]
    public void FileFromBeforeRoadTrips_Loaded_HasNoTripAndKeepsItsDays()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, """{ "Version": 1, "Unit": "Miles", "DailyMeters": { "2026-12-14": 12.5 } }""");

        var snapshot = new JsonOdometerStore(_path).Load();

        Assert.AreEqual((null, 1), ((TripState?)snapshot.Trip, snapshot.DailyMeters.Count));
    }

    [TestMethod]
    public void SavedPages_LoadedByANewStore_ComeBackUnchanged()
    {
        var pages = new Dictionary<DateOnly, double> { [new DateOnly(2026, 12, 25)] = 12.0556, [new DateOnly(2026, 12, 26)] = 3 };
        new JsonOdometerStore(_path).Save(new OdometerSnapshot(DistanceUnit.Miles, new Dictionary<DateOnly, double>(), DailyPages: pages));

        CollectionAssert.AreEquivalent(pages.ToList(), new JsonOdometerStore(_path).Load().DailyPages!.ToList());
    }

    [TestMethod]
    public void FileFromBeforeScrolling_LoadedAndSavedAgain_KeepsItsDaysUnitAndTrip()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, """
            {
              "Version": 1,
              "Unit": "Kilometers",
              "DailyMeters": { "2026-12-14": 12.5, "2026-12-24": 900.25 },
              "Trip": { "RouteId": "route-66", "MetersAtStart": 10.5, "StartedOn": "2026-12-15" }
            }
            """);
        var store = new JsonOdometerStore(_path);

        store.Save(store.Load() with { DailyPages = new Dictionary<DateOnly, double> { [new DateOnly(2026, 12, 26)] = 2 } });

        var loaded = store.Load();
        Assert.AreEqual(
            (DistanceUnit.Kilometers, new TripState("route-66", 10.5, new DateOnly(2026, 12, 15)), 12.5, 900.25, 2, 2.0),
            (loaded.Unit, loaded.Trip, loaded.DailyMeters[new DateOnly(2026, 12, 14)], loaded.DailyMeters[new DateOnly(2026, 12, 24)],
                loaded.DailyMeters.Count, loaded.DailyPages![new DateOnly(2026, 12, 26)]));
    }

    [TestMethod]
    public void SavedDays_WrittenToDisk_UseYearMonthDayKeys()
    {
        new JsonOdometerStore(_path).Save(new OdometerSnapshot(
            DistanceUnit.Miles, new Dictionary<DateOnly, double> { [new DateOnly(2026, 1, 5)] = 1 }));

        StringAssert.Contains(File.ReadAllText(_path), "\"2026-01-05\"");
    }

    [TestMethod]
    public void CorruptFile_Loaded_StartsEmptyAndKeepsABackupOfTheBadFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, "{ this is not json");
        var clock = TestClock.AtLocal(2026, 12, 14, 9, 30, 5);

        var snapshot = new JsonOdometerStore(_path, clock.Provider).Load();

        Assert.AreEqual(0, snapshot.DailyMeters.Count);
        Assert.AreEqual("{ this is not json", File.ReadAllText(_path + ".bad-20261214-093005"));
    }
}
