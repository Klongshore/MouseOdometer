namespace MouseOdometer.Core.Tests;

[TestClass]
public sealed class RoadTripTests
{
    private const double Mile = 1609.344;
    private static readonly DateOnly Dec14 = new(2026, 12, 14);

    // Three stops on the equator, one degree of longitude apart; with knownLengthMeters each leg is 10 km.
    private static readonly Route TwentyKmRoute = Route.Build(
        "test", "Test route", "", roadFactor: 1, knownLengthMeters: 20_000,
        ("Start", 0, 0), ("Middle", 0, 1), ("Finish", 0, 2));

    [TestMethod]
    public void TwoPointsOneDegreeApartOnTheEquator_Measured_AreAbout111Kilometers()
    {
        var meters = new GeoPoint(0, 0).DistanceTo(new GeoPoint(0, 1));

        Assert.AreEqual(111_195, meters, 1);
    }

    [TestMethod]
    public void StopsWithARoadFactor_RouteBuilt_StretchesStraightLinesByThatFactor()
    {
        var route = Route.Build("t", "t", "", roadFactor: 1.5, knownLengthMeters: null, ("A", 0, 0), ("B", 0, 1));

        Assert.AreEqual(166_793, route.LengthMeters, 2);
    }

    [TestMethod]
    public void StopsWithAKnownLength_RouteBuilt_EndsAtExactlyThatLength()
    {
        CollectionAssert.AreEqual(
            new[] { 0.0, 10_000, 20_000 },
            TwentyKmRoute.Waypoints.Select(w => Math.Round(w.MetersFromStart, 6)).ToArray());
    }

    [TestMethod]
    public void TripJustStarted_ProgressAsked_IsAtTheStartHeadingForTheSecondStop()
    {
        var progress = RoadTrip.Progress(TwentyKmRoute, 0);

        Assert.AreEqual(("Start", "Middle", 10_000.0), (progress.LastReached.Name, progress.NextWaypoint!.Name, progress.MetersToNext));
    }

    [TestMethod]
    public void HalfwayAlongTheFirstLeg_ProgressAsked_PositionIsMidwayBetweenTheStops()
    {
        var progress = RoadTrip.Progress(TwentyKmRoute, 5_000);

        Assert.AreEqual(new GeoPoint(0, 0.5), progress.Position);
    }

    [TestMethod]
    public void ExactlyAtAStop_ProgressAsked_CountsThatStopAsReached()
    {
        var progress = RoadTrip.Progress(TwentyKmRoute, 10_000);

        Assert.AreEqual(("Middle", "Finish"), (progress.LastReached.Name, progress.NextWaypoint!.Name));
    }

    [TestMethod]
    public void TravelledPastTheEnd_ProgressAsked_IsFinishedAtTheLastStop()
    {
        var progress = RoadTrip.Progress(TwentyKmRoute, 25_000);

        Assert.AreEqual((true, 1.0, new GeoPoint(0, 2)), (progress.Finished, progress.Fraction, progress.Position));
    }

    [TestMethod]
    public void TripStartedPartWayThroughTheOdometer_DistanceAsked_CountsOnlyWhatCameAfter()
    {
        var log = new OdometerLog(new[] { KeyValuePair.Create(Dec14, 3_000.0) });
        var trip = new TripState("test", MetersAtStart: 1_000, Dec14);

        Assert.AreEqual(2_000, RoadTrip.MetersTraveled(trip, log));
    }

    [TestMethod]
    public void SeveralDaysOfTravel_MilestonesAsked_ShowTheDayEachStopWasReached()
    {
        // The trip started with 1 km already on the odometer.
        var log = new OdometerLog(new[]
        {
            KeyValuePair.Create(Dec14, 4_000.0),              // odometer 4 km  -> 3 km into the trip
            KeyValuePair.Create(Dec14.AddDays(1), 8_000.0),   // odometer 12 km -> 11 km: Middle reached
            KeyValuePair.Create(Dec14.AddDays(2), 2_000.0),   // odometer 14 km -> 13 km
        });
        var trip = new TripState("test", MetersAtStart: 1_000, Dec14);

        var milestones = RoadTrip.Milestones(TwentyKmRoute, trip, log);

        CollectionAssert.AreEqual(
            new DateOnly?[] { Dec14, Dec14.AddDays(1), null },
            milestones.Select(m => m.ReachedOn).ToArray());
    }

    [TestMethod]
    public void SteadyTwoKilometersADay_ArrivalEstimated_IsWhenTheRestIsCovered()
    {
        var log = new OdometerLog(Enumerable.Range(0, 14).Select(i => KeyValuePair.Create(Dec14.AddDays(-i), 2_000.0)));
        var progress = RoadTrip.Progress(TwentyKmRoute, 13_000); // 7 km to go at 2 km a day = 4 days

        Assert.AreEqual(Dec14.AddDays(4), RoadTrip.EstimatedArrival(progress, log, Dec14));
    }

    [TestMethod]
    public void NoMovementInTheLastTwoWeeks_ArrivalEstimated_HasNoEstimate()
    {
        var log = new OdometerLog(new[] { KeyValuePair.Create(Dec14.AddDays(-30), 5_000.0) });

        Assert.IsNull(RoadTrip.EstimatedArrival(RoadTrip.Progress(TwentyKmRoute, 5_000), log, Dec14));
    }

    [TestMethod]
    public void BundledRoutes_Checked_HaveUniqueIdsAndStopsInTravelOrder()
    {
        var problems = Routes.All
            .Where(r => r.Waypoints.Zip(r.Waypoints.Skip(1)).Any(p => p.Second.MetersFromStart <= p.First.MetersFromStart))
            .Select(r => r.Name)
            .Concat(Routes.All.GroupBy(r => r.Id).Where(g => g.Count() > 1).Select(g => "duplicate id " + g.Key))
            .ToList();

        Assert.AreEqual(0, problems.Count, string.Join(", ", problems));
    }

    [TestMethod]
    public void BundledRoutes_Listed_RunShortestFirstFromTheStripToRoute66()
    {
        var lengthsInMiles = Routes.All.Select(r => r.LengthMeters / Mile).ToList();

        Assert.AreEqual(
            (true, "Las Vegas Strip", "Route 66", 2448.0),
            (lengthsInMiles.SequenceEqual(lengthsInMiles.Order()), Routes.All[0].Name, Routes.All[^1].Name, Math.Round(lengthsInMiles[^1])));
    }

    [TestMethod]
    public void UnknownRouteId_LookedUp_FallsBackToTheDefaultRoute()
    {
        Assert.AreEqual(Routes.Default, Routes.ById("no-such-route"));
    }
}
