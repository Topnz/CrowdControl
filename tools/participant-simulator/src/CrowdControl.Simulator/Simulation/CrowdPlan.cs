using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// How one event's simulated phones spread over its area, so the counts that come out of the whole
/// pipeline (ingestion, RabbitMQ, processing-server's Boundary.Contains) show every capacity level.
/// <para>
/// Every zone with a capacity gets a profile from its ID, the same as the dashboard's ?feed=sim
/// (SimulatedHeatmapFeed.ProfileFor, copied, since the solutions share no code): it swings around
/// 40–78 %, 90 %, 100 % or 110 % of its capacity at its own pace. The zone gets enough participants
/// for the top of its swing (its "home" participants); at any moment the first
/// <see cref="ZonePlan.HomeAt"/> of them head for the zone and the rest wait just outside it, so
/// the count follows the profile with the delay of real people walking. The other participants
/// roam: they visit the zones without a capacity, or spots that lie in no zone with a capacity.
/// </para>
/// <para>
/// A zone inside another one (a stage front inside its stage) also counts in the outer zone, so
/// the outer zone's home participants are only the ones its inner zones do not bring.
/// </para>
/// <para>
/// With <see cref="Churn"/>, phones come and go, so the event's total swings a little; a zone
/// sends in more of its home participants to make up for the ones that are away, so it still
/// holds its level.
/// </para>
/// </summary>
public sealed class CrowdPlan
{
    /// <summary>With an automatic number of participants, this share of them roams.</summary>
    public const double RoamerShare = 0.2;
    // An event without capacities: a roamer heads for a zone this often, else a random spot (as before)
    private const double ZoneShareWithoutCapacities = 0.7;
    // An event with capacities: a roamer heads for a zone without a capacity this often
    private const double NoCapacityZoneShare = 0.5;
    // A spot this far inside its zone (north/south and east/west), so the phone's GPS error
    // (Participant.Report, at most 12.5 m each way) seldom moves the reported position out of it
    private const double MarginMetres = 13;
    // Where a home participant waits while the zone does not want it: within this distance of the zone
    private const double AwayRadiusMetres = 150;
    // A participant moving on inside its zone picks a spot this close first, so it does not cross
    // the zone, and the zones inside it, on its way
    private const double NearbyMetres = 25;
    private const int Attempts = 200;

    private readonly Shape _area;
    private readonly IReadOnlyList<Shape> _zonesWithoutCapacity;

    private CrowdPlan(EventDto @event, IReadOnlyList<ZonePlan> zones, int participants, Churn? churn)
    {
        Event = @event;
        Churn = churn;
        Zones = zones;
        Participants = participants;
        _area = new Shape(@event.Area);
        _zonesWithoutCapacity = @event.Zones.Where(zone => zone.Capacity is null).Select(zone => new Shape(zone.Area)).ToList();
    }

    /// <summary>The event the plan is for.</summary>
    public EventDto Event { get; }
    /// <summary>The zones with a capacity, each with its profile and home participants.</summary>
    public IReadOnlyList<ZonePlan> Zones { get; }
    /// <summary>How phones come and go, or null when every phone shares all the time (--no-churn).</summary>
    public Churn? Churn { get; }
    /// <summary>All the event's participants: home participants and roamers.</summary>
    public int Participants { get; }
    /// <summary>Participants with a home zone.</summary>
    public int Homed => Zones.Sum(zone => zone.Assigned);
    /// <summary>Participants without a home zone.</summary>
    public int Roamers => Participants - Homed;
    /// <summary>
    /// True when the given number of participants was too small for the profiles, so every zone
    /// was scaled down by the same share and lies below its level.
    /// </summary>
    public bool ScaledDown => Zones.Count > 0 && Zones[0].Scale < 1;

    /// <summary>
    /// The plan for an event. <paramref name="participants"/> null means automatic: enough home
    /// participants for every zone's profile, plus <see cref="RoamerShare"/> roamers (at least
    /// <paramref name="minimum"/> in all). With <paramref name="churn"/>, phones come and go.
    /// </summary>
    public static CrowdPlan For(EventDto @event, int? participants, int minimum = 200, bool churn = true)
    {
        Churn? comingAndGoing = churn ? new Churn(@event.EventId) : null;
        List<ZonePlan> zones = @event.Zones
            .Where(zone => zone.Capacity is > 0)
            .Select(zone => new ZonePlan(zone, zone.Capacity!.Value, comingAndGoing))
            .ToList();
        ZonePlan.Nest(zones);

        int needed = zones.Sum(zone => zone.AssignedAt(1.0));
        int total = participants ?? Math.Max(minimum, (int)Math.Ceiling(needed / (1 - RoamerShare)));
        // Keeps a fifth roaming also when the number is given; fewer home participants lower every zone alike
        double scale = needed == 0 ? 1 : Math.Min(1, total * (1 - RoamerShare) / needed);
        foreach (ZonePlan zone in zones)
        {
            zone.Scale = scale;
            zone.Assigned = zone.AssignedAt(scale);
        }
        return new CrowdPlan(@event, zones, total, comingAndGoing);
    }

    /// <summary>
    /// Creates the participants, each with its own random generator from <paramref name="seeds"/>,
    /// placed where the plan wants them at <paramref name="elapsed"/>.
    /// </summary>
    public List<Participant> CreateParticipants(Random seeds, TimeSpan elapsed)
    {
        List<Participant> participants = new List<Participant>(Participants);
        foreach (ZonePlan zone in Zones)
        {
            for (int rank = 0; rank < zone.Assigned; rank++)
            {
                participants.Add(new Participant(this, zone, rank, new Random(seeds.Next()), elapsed));
            }
        }
        while (participants.Count < Participants)
        {
            participants.Add(new Participant(this, null, 0, new Random(seeds.Next()), elapsed));
        }
        return participants;
    }

    /// <summary>True when the point lies inside the event's area.</summary>
    public bool InArea(GeoPointDto point) => _area.Contains(point);

    /// <summary>
    /// A spot inside the zone and in no other zone with a capacity than the ones around it; close
    /// to <paramref name="near"/> when one is given and there is room.
    /// </summary>
    public GeoPointDto HomeSpot(ZonePlan zone, Random random, GeoPointDto? near = null)
    {
        if (near is { } from)
        {
            for (int attempt = 0; attempt < Attempts / 4; attempt++)
            {
                GeoPointDto spot = Geo.Move(from, Spread(random, NearbyMetres), Spread(random, NearbyMetres));
                if (Around(spot, margin: true).All(point => zone.Shape.Contains(point) && !InOtherZone(point, zone)))
                {
                    return spot;
                }
            }
        }
        foreach (bool margin in new[] { true, false })
        {
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                GeoPointDto spot = zone.Shape.RandomPoint(random);
                if (Around(spot, margin).All(point => zone.Shape.Contains(point) && !InOtherZone(point, zone)))
                {
                    return spot;
                }
            }
        }
        // A tiny zone, or one covered by others: any spot in it
        return Geo.RandomPointInside(zone.Zone.Area, random);
    }

    /// <summary>A spot near the zone that lies in no zone with a capacity, where its participant waits.</summary>
    public GeoPointDto AwaySpot(ZonePlan zone, Random random)
    {
        GeoPointDto centre = zone.Shape.Centre;
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            GeoPointDto spot = Geo.Move(centre, Spread(random, AwayRadiusMetres), Spread(random, AwayRadiusMetres));
            if (IsFree(spot, margin: true))
            {
                return spot;
            }
        }
        return FreeSpot(random);
    }

    /// <summary>Where a roamer heads next.</summary>
    public GeoPointDto RoamSpot(Random random)
    {
        if (Zones.Count == 0)
        {
            // No capacities: the crowd gathers in the zones, as the simulator always did
            return Event.Zones.Count > 0 && random.NextDouble() < ZoneShareWithoutCapacities
                ? Geo.RandomPointInside(Event.Zones[random.Next(Event.Zones.Count)].Area, random)
                : Geo.RandomPointInside(Event.Area, random);
        }

        if (_zonesWithoutCapacity.Count > 0 && random.NextDouble() < NoCapacityZoneShare)
        {
            Shape zone = _zonesWithoutCapacity[random.Next(_zonesWithoutCapacity.Count)];
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                GeoPointDto spot = zone.RandomPoint(random);
                if (IsFree(spot, margin: false))
                {
                    return spot;
                }
            }
        }
        return FreeSpot(random);
    }

    private GeoPointDto FreeSpot(Random random)
    {
        foreach (bool margin in new[] { true, false })
        {
            for (int attempt = 0; attempt < Attempts * 5; attempt++)
            {
                GeoPointDto spot = _area.RandomPoint(random);
                if (IsFree(spot, margin))
                {
                    return spot;
                }
            }
        }
        // The zones cover the whole area
        return Geo.RandomPointInside(Event.Area, random);
    }

    // Inside the area and in no zone with a capacity, also a margin away from them
    private bool IsFree(GeoPointDto spot, bool margin) =>
        Around(spot, margin).All(point => _area.Contains(point) && !Zones.Any(zone => zone.Shape.Contains(point)));

    // In a zone with a capacity that is neither this zone nor one around it
    private bool InOtherZone(GeoPointDto point, ZonePlan home) =>
        Zones.Any(zone => zone != home && !home.Outer.Contains(zone) && zone.Shape.Contains(point));

    private static IEnumerable<GeoPointDto> Around(GeoPointDto spot, bool margin)
    {
        yield return spot;
        if (!margin)
        {
            yield break;
        }
        yield return Geo.Move(spot, MarginMetres, MarginMetres);
        yield return Geo.Move(spot, MarginMetres, -MarginMetres);
        yield return Geo.Move(spot, -MarginMetres, MarginMetres);
        yield return Geo.Move(spot, -MarginMetres, -MarginMetres);
    }

    private static double Spread(Random random, double metres) => (random.NextDouble() * 2 - 1) * metres;
}

/// <summary>One zone with a capacity in a <see cref="CrowdPlan"/>: its profile and home participants.</summary>
public sealed class ZonePlan
{
    // The dashboard's ?feed=sim profiles (SimulatedHeatmapFeed.Profiles): a level as a share of the
    // capacity, and how far the count swings around it. Picked by zone ID, so a zone has the same
    // level in ?feed=sim and with the simulator.
    private static readonly (double Level, double Swing)[] Profiles =
    [
        (0.40, 0.06), (0.55, 0.06), (0.65, 0.05), (0.78, 0.05), (0.60, 0.08),
        (0.90, 0.04), (0.90, 0.04), (1.00, 0.05), (1.00, 0.05), (1.10, 0.05)
    ];

    private readonly Churn? _churn;

    internal ZonePlan(ZoneDto zone, int capacity, Churn? churn = null)
    {
        _churn = churn;
        Zone = zone;
        Capacity = capacity;
        Shape = new Shape(zone.Area);
        (Level, Swing) = ProfileFor(zone.ZoneId);
        // Every zone swings at its own pace, between 1.5 and 5 minutes, as in the dashboard
        int hash = zone.ZoneId.GetHashCode() & 0x7FFFFFFF;
        PeriodSeconds = 90 + hash % 210;
        Phase = hash % 628 / 100.0;
    }

    /// <summary>The zone.</summary>
    public ZoneDto Zone { get; }
    /// <summary>The zone's capacity (ID-27).</summary>
    public int Capacity { get; }
    /// <summary>The level the count swings around, as a share of the capacity.</summary>
    public double Level { get; }
    /// <summary>How far the count swings above and below the level, as a share of the capacity.</summary>
    public double Swing { get; }
    /// <summary>The length of one swing in seconds.</summary>
    public double PeriodSeconds { get; }
    /// <summary>Where in its swing the zone starts, in radians.</summary>
    public double Phase { get; }
    /// <summary>Lowers every count alike when the run has too few participants; 1 otherwise.</summary>
    public double Scale { get; internal set; } = 1;
    /// <summary>How many participants have this zone as their home.</summary>
    public int Assigned { get; internal set; }
    /// <summary>The zones right inside this one, whose participants count here too.</summary>
    public IReadOnlyList<ZonePlan> Inner { get; private set; } = [];
    /// <summary>The zones this one lies inside, at every depth.</summary>
    public IReadOnlyList<ZonePlan> Outer { get; private set; } = [];

    internal Shape Shape { get; }

    /// <summary>A zone's profile from its ID, the same as the dashboard's SimulatedHeatmapFeed.ProfileFor.</summary>
    public static (double Level, double Swing) ProfileFor(Guid zoneId) =>
        Profiles[(zoneId.GetHashCode() & 0x7FFFFFFF) % Profiles.Length];

    /// <summary>The share of the capacity the zone should hold <paramref name="elapsed"/> into the run.</summary>
    public double LevelAt(TimeSpan elapsed) =>
        Math.Max(0, Level + Swing * Math.Sin(2 * Math.PI * elapsed.TotalSeconds / PeriodSeconds + Phase));

    /// <summary>The count the zone should have then, with its inner zones' participants.</summary>
    public double WantedAt(TimeSpan elapsed) => LevelAt(elapsed) * Capacity * Scale;

    /// <summary>
    /// How many of the zone's home participants should head for it then: the ones it needs, and as
    /// many more as make up for those who are away at the time (Churn).
    /// </summary>
    public int HomeAt(TimeSpan elapsed)
    {
        double fromInner = Inner.Sum(zone => zone.WantedAt(elapsed));
        double sharing = _churn?.SharingAt(elapsed) ?? 1;
        return Math.Clamp((int)Math.Round((WantedAt(elapsed) - fromInner) / sharing), 0, Assigned);
    }

    // Enough home participants for the top of the swing while the most phones are away, less what
    // the inner zones bring at least
    internal int AssignedAt(double scale)
    {
        double top = (Level + Swing) * Capacity * scale;
        double fromInner = Inner.Sum(zone => Math.Max(0, zone.Level - zone.Swing) * zone.Capacity * scale);
        double sharing = _churn is null ? 1 : 1 - Churn.MaxAway;
        return (int)Math.Ceiling(Math.Max(0, top - fromInner) / sharing);
    }

    // A zone lies inside another when its centre does and it is smaller; Inner keeps only the
    // nearest level, so a zone two levels down is not subtracted twice
    internal static void Nest(IReadOnlyList<ZonePlan> zones)
    {
        bool IsInside(ZonePlan inner, ZonePlan outer) =>
            inner != outer && inner.Shape.SizeSquareMetres < outer.Shape.SizeSquareMetres && outer.Shape.Contains(inner.Shape.Centre);

        foreach (ZonePlan zone in zones)
        {
            zone.Outer = zones.Where(outer => IsInside(zone, outer)).ToList();
            List<ZonePlan> inside = zones.Where(inner => IsInside(inner, zone)).ToList();
            zone.Inner = inside.Where(inner => !inside.Any(middle => IsInside(inner, middle))).ToList();
        }
    }
}

/// <summary>A polygon with its bounding box, so most points are rejected without walking its edges.</summary>
internal sealed class Shape
{
    private const double MetresPerDegree = 111_320;
    private readonly IReadOnlyList<GeoPointDto> _corners;
    private readonly double _south, _north, _west, _east;

    public Shape(IReadOnlyList<GeoPointDto> corners)
    {
        _corners = corners;
        _south = corners.Min(point => point.Latitude);
        _north = corners.Max(point => point.Latitude);
        _west = corners.Min(point => point.Longitude);
        _east = corners.Max(point => point.Longitude);
        Centre = new GeoPointDto(corners.Average(point => point.Latitude), corners.Average(point => point.Longitude));

        // Shoelace formula on a flat projection; only used to compare zones
        double eastScale = MetresPerDegree * Math.Cos(Centre.Latitude * Math.PI / 180);
        double twice = 0;
        for (int i = 0, j = corners.Count - 1; i < corners.Count; j = i++)
        {
            twice += corners[j].Longitude * eastScale * corners[i].Latitude * MetresPerDegree
                     - corners[i].Longitude * eastScale * corners[j].Latitude * MetresPerDegree;
        }
        SizeSquareMetres = Math.Abs(twice) / 2;
    }

    /// <summary>The average of the corners.</summary>
    public GeoPointDto Centre { get; }
    /// <summary>The polygon's size in square metres (approximately).</summary>
    public double SizeSquareMetres { get; }

    public bool Contains(GeoPointDto point) =>
        point.Latitude >= _south && point.Latitude <= _north && point.Longitude >= _west && point.Longitude <= _east
        && Geo.Contains(_corners, point.Latitude, point.Longitude);

    /// <summary>A random point inside the polygon.</summary>
    public GeoPointDto RandomPoint(Random random) => Geo.RandomPointInside(_corners, random);
}
