namespace MouseOdometer.Core;

/// <summary>
/// The routes that come with the app, shortest first. Landmark positions are bundled, so nothing
/// is downloaded. Distances are close estimates, not turn-by-turn road measurements.
/// </summary>
public static class Routes
{
    private const double Mile = DistanceFormatter.MetersPerMile;

    public static Route LasVegasStrip { get; } = Route.Build(
        "las-vegas-strip", "Las Vegas Strip",
        "From the Welcome to Fabulous Las Vegas sign up the Strip to the STRAT tower.",
        roadFactor: 1.0, knownLengthMeters: null,
        ("Welcome to Fabulous Las Vegas sign", 36.0820, -115.1728),
        ("Mandalay Bay", 36.0920, -115.1735),
        ("Luxor pyramid", 36.0960, -115.1735),
        ("Excalibur castle", 36.0990, -115.1735),
        ("New York-New York", 36.1020, -115.1730),
        ("Eiffel Tower and Bellagio fountains", 36.1128, -115.1722),
        ("Caesars Palace", 36.1170, -115.1722),
        ("The Mirage volcano", 36.1210, -115.1718),
        ("Venetian canals", 36.1225, -115.1705),
        ("Treasure Island", 36.1247, -115.1700),
        ("Wynn", 36.1270, -115.1690),
        ("Circus Circus", 36.1365, -115.1630),
        ("Sahara", 36.1425, -115.1585),
        ("The STRAT tower", 36.1475, -115.1560));

    public static Route ManhattanWalk { get; } = Route.Build(
        "manhattan-walk", "Manhattan on foot",
        "Battery Park to Central Park's Bethesda Fountain, past the big Manhattan sights.",
        roadFactor: 1.25, knownLengthMeters: null,
        ("Battery Park", 40.7033, -74.0170),
        ("Charging Bull on Wall Street", 40.7056, -74.0134),
        ("9/11 Memorial", 40.7115, -74.0134),
        ("City Hall and the Brooklyn Bridge", 40.7127, -74.0059),
        ("Washington Square Arch", 40.7316, -73.9971),
        ("Flatiron Building", 40.7411, -73.9897),
        ("Empire State Building", 40.7484, -73.9857),
        ("Times Square", 40.7580, -73.9855),
        ("Rockefeller Center", 40.7587, -73.9787),
        ("The Plaza and Grand Army Plaza", 40.7646, -73.9744),
        ("Bethesda Fountain, Central Park", 40.7740, -73.9708));

    public static Route SanFranciscoTour { get; } = Route.Build(
        "san-francisco-tour", "San Francisco sights",
        "Fisherman's Wharf across the city to the Golden Gate Bridge vista point.",
        roadFactor: 1.3, knownLengthMeters: null,
        ("Fisherman's Wharf", 37.8080, -122.4177),
        ("Lombard Street", 37.8021, -122.4187),
        ("Coit Tower", 37.8024, -122.4058),
        ("Chinatown Dragon Gate", 37.7908, -122.4058),
        ("Union Square", 37.7880, -122.4075),
        ("The Painted Ladies", 37.7762, -122.4328),
        ("Conservatory of Flowers, Golden Gate Park", 37.7720, -122.4602),
        ("Cliff House at Ocean Beach", 37.7785, -122.5136),
        ("Golden Gate Bridge", 37.8078, -122.4750),
        ("Golden Gate Bridge vista point", 37.8324, -122.4795));

    public static Route RoadToHana { get; } = Route.Build(
        "road-to-hana", "Road to Hana, Maui",
        "Kahului to Hana along Maui's twisting coast road: waterfalls, rainforest and black sand.",
        roadFactor: 1.0, knownLengthMeters: 52 * Mile,
        ("Kahului", 20.8986, -156.4305),
        ("Paia town", 20.9097, -156.3698),
        ("Ho'okipa Beach", 20.9339, -156.3567),
        ("Twin Falls", 20.9119, -156.2422),
        ("Garden of Eden Arboretum", 20.9006, -156.2007),
        ("Ke'anae Peninsula", 20.8628, -156.1459),
        ("Upper Waikani Falls", 20.8270, -156.1095),
        ("Wai'anapanapa black sand beach", 20.7871, -156.0027),
        ("Hana Bay", 20.7567, -155.9858));

    public static Route PacificCoastHighway { get; } = Route.Build(
        "pacific-coast-highway", "Pacific Coast Highway",
        "Down the California coast from the Golden Gate Bridge to the Santa Monica Pier.",
        roadFactor: 1.0, knownLengthMeters: 460 * Mile,
        ("Golden Gate Bridge", 37.8078, -122.4750),
        ("Half Moon Bay", 37.4636, -122.4286),
        ("Santa Cruz Boardwalk", 36.9644, -122.0177),
        ("Monterey Bay Aquarium", 36.6182, -121.9018),
        ("Carmel-by-the-Sea", 36.5552, -121.9233),
        ("Bixby Creek Bridge", 36.3715, -121.9017),
        ("Big Sur", 36.2516, -121.7856),
        ("McWay Falls", 36.1578, -121.6720),
        ("Piedras Blancas elephant seals", 35.6630, -121.2580),
        ("Hearst Castle", 35.6416, -121.1883),
        ("Morro Rock", 35.3699, -120.8676),
        ("Pismo Beach Pier", 35.1386, -120.6430),
        ("Santa Barbara", 34.4100, -119.6853),
        ("Malibu Pier", 34.0378, -118.6773),
        ("Santa Monica Pier", 34.0094, -118.4973));

    public static Route Route66 { get; } = Route.Build(
        "route-66", "Route 66",
        "The Mother Road: Chicago to the Santa Monica Pier across eight states.",
        roadFactor: 1.0, knownLengthMeters: 2448 * Mile,
        ("Chicago, the start of Route 66", 41.8796, -87.6248),
        ("Pontiac, Illinois", 40.8809, -88.6298),
        ("Springfield, Illinois", 39.7817, -89.6501),
        ("Chain of Rocks Bridge, St. Louis", 38.7606, -90.1765),
        ("Cuba, Missouri", 38.0628, -91.4035),
        ("Springfield, Missouri", 37.2090, -93.2923),
        ("Joplin, Missouri", 37.0842, -94.5133),
        ("Galena, Kansas", 37.0759, -94.6399),
        ("Blue Whale of Catoosa", 36.1951, -95.7343),
        ("Tulsa", 36.1540, -95.9928),
        ("Oklahoma City", 35.4676, -97.5164),
        ("Elk City, Oklahoma", 35.4120, -99.4043),
        ("Cadillac Ranch, Amarillo", 35.1872, -101.9871),
        ("Midpoint Cafe, Adrian, Texas", 35.2742, -102.6652),
        ("Tucumcari, New Mexico", 35.1717, -103.7250),
        ("Albuquerque", 35.0844, -106.6504),
        ("Gallup, New Mexico", 35.5281, -108.7426),
        ("Petrified Forest", 34.9100, -109.8068),
        ("Standin' on the Corner, Winslow", 35.0242, -110.6974),
        ("Flagstaff", 35.1983, -111.6513),
        ("Williams, Arizona", 35.2495, -112.1910),
        ("Seligman, Arizona", 35.3256, -112.8749),
        ("Kingman, Arizona", 35.1894, -114.0530),
        ("Oatman, Arizona", 35.0264, -114.3830),
        ("Needles, California", 34.8481, -114.6141),
        ("Barstow, California", 34.8958, -117.0173),
        ("Wigwam Motel, San Bernardino", 34.1059, -117.3489),
        ("Santa Monica Pier, end of the trail", 34.0094, -118.4973));

    /// <summary>Shortest first.</summary>
    public static IReadOnlyList<Route> All { get; } = new[]
    {
        LasVegasStrip, ManhattanWalk, SanFranciscoTour, RoadToHana, PacificCoastHighway, Route66,
    };

    public static Route Default => LasVegasStrip;

    public static Route ById(string? id) => All.FirstOrDefault(r => r.Id == id) ?? Default;
}
