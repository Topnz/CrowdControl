using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// The fake data's festival (?feed=fake), made to look like Smukfest in the beech forest
/// Skanderborg Dyrehave: <see cref="FakeEventsApi"/> uses it as its demo event and
/// <see cref="FakeHeatmapFeed"/> sends the crowd at it, so the map, the zone list and the
/// counters agree.
/// <para>
/// Made up for development: the stage names are Smukfest's five stages (lex.dk, "Smukfest"), but
/// the area, the stages' positions, the capacities and the crowd are not the real festival's.
/// Rectangles keep it simple: the fake only checks "inside" against rectangles.
/// </para>
/// </summary>
public static class FakeSmukfest
{
    public const string Name = "Smukfest 2026 (fake)";

    // The festival area, roughly the size of the festival site (about 670 × 930 m)
    public const double South = 56.0285;
    public const double North = 56.0345;
    public const double West = 9.9330;
    public const double East = 9.9480;

    /// <summary>One stage area: a zone with its capacity and the range its fake count is drawn from.</summary>
    public sealed record Stage(string Name, double South, double North, double West, double East, int? Capacity, int MinCount, int MaxCount)
    {
        /// <summary>True if the point lies in the stage's rectangle.</summary>
        public bool Contains(double latitude, double longitude) =>
            latitude >= South && latitude <= North && longitude >= West && longitude <= East;
    }

    /// <summary>
    /// The zones, chosen so every case the Active Event page must show occurs: nearly full
    /// (Bøgescenerne, at least 90 %), over capacity (Teltet), room to spare (Stjernescenen,
    /// The Hood) and no capacity (Udsigten).
    /// </summary>
    public static readonly IReadOnlyList<Stage> Stages =
    [
        new Stage("Bøgescenerne", 56.0300, 56.0322, 9.9350, 9.9395, Capacity: 20000, MinCount: 18000, MaxCount: 20000),
        new Stage("Teltet", 56.0328, 56.0338, 9.9405, 9.9425, Capacity: 4000, MinCount: 4100, MaxCount: 4600),
        new Stage("Stjernescenen", 56.0295, 56.0310, 9.9420, 9.9450, Capacity: 6000, MinCount: 2000, MaxCount: 3500),
        new Stage("The Hood", 56.0315, 56.0325, 9.9440, 9.9462, Capacity: 1500, MinCount: 600, MaxCount: 1200),
        new Stage("Udsigten", 56.0333, 56.0342, 9.9345, 9.9365, Capacity: null, MinCount: 200, MaxCount: 800)
    ];

    /// <summary>The participants walking between the stages, outside every zone.</summary>
    public const int MinWalking = 3000;
    public const int MaxWalking = 5000;

    /// <summary>The festival's area as a rectangle.</summary>
    public static List<GeoPointDto> Area() => Rectangle(South, North, West, East);

    /// <summary>The stages as zones, each with a new ID.</summary>
    public static List<ZoneDto> Zones() => Stages
        .Select(stage => new ZoneDto
        {
            ZoneId = Guid.CreateVersion7(),
            Name = stage.Name,
            Area = Rectangle(stage.South, stage.North, stage.West, stage.East),
            Capacity = stage.Capacity
        })
        .ToList();

    internal static List<GeoPointDto> Rectangle(double south, double north, double west, double east)
    {
        return
        [
            new GeoPointDto { Latitude = south, Longitude = west },
            new GeoPointDto { Latitude = north, Longitude = west },
            new GeoPointDto { Latitude = north, Longitude = east },
            new GeoPointDto { Latitude = south, Longitude = east }
        ];
    }
}
