namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>How the number of participants in an event's area follows the time of day.</summary>
public enum DemoRhythm
{
    /// <summary>The festival site: few in the morning, most in the evening and around midnight.</summary>
    Festival,

    /// <summary>A camping area: full at night and in the morning, emptier while the concerts play.</summary>
    Camping
}

/// <summary>What a zone is, so the history can give each kind its own rhythm (a stage fills up for
/// its concerts, a camp at night, a bar in the evening).</summary>
public enum DemoZoneKind
{
    Stage,
    StageFront,
    Bar,
    Food,
    Lounge,
    Path,
    Entrance,
    Facility,
    Camp
}

/// <summary>A point in metres from the centre of its area: East to the east, North to the north.</summary>
public sealed record DemoPoint(double East, double North);

/// <summary>
/// A zone of a layout. Area is in metres from the layout's centre and lies inside the layout's
/// area. Share is the part of the event's participants that is usually in the zone; the history
/// and the simulation vary it. Busiest, for a zone with a capacity, is how full it gets at its
/// busiest moments (1 = exactly full); left out, the history picks one.
/// </summary>
public sealed record DemoZone(string Name, DemoZoneKind Kind, IReadOnlyList<DemoPoint> Area, int? Capacity, double Share,
    double? Busiest = null);

/// <summary>
/// One of Smukfest's three areas in Dyrehaven, Skanderborg: the festival site or one of the two
/// camping areas. Centre is in metres from <see cref="DemoCatalogue.SiteLatitude"/>,
/// <see cref="DemoCatalogue.SiteLongitude"/>; Area and the zones' areas are in metres from Centre.
/// The zones are ordered by importance, so an event that uses only some of them takes the first.
/// </summary>
public sealed record DemoLayout(DemoPoint Centre, IReadOnlyList<DemoPoint> Area, DemoRhythm Rhythm, IReadOnlyList<DemoZone> Zones);

/// <summary>A span of time in UTC, from Start (included) to End (not included).</summary>
public sealed record DemoWindow(DateTime Start, DateTime End)
{
    public bool Contains(DateTime time) => time >= Start && time < End;
}

/// <summary>
/// One event of the catalogue: a layout with its own name, time span (UTC), send interval, peak
/// (the most participants in the whole area at once) and zones. Rain moves people from the open
/// stages to the tent, the bars and the camps. Outages are times the Api was down, so the history
/// has a gap there, as the real recorder leaves one.
/// </summary>
public sealed record DemoEvent(string Name, DemoLayout Layout, DateTime StartTime, DateTime EndTime,
    int SendIntervalSeconds, int Peak, IReadOnlyList<DemoZone> Zones,
    IReadOnlyList<DemoWindow>? Rain = null, IReadOnlyList<DemoWindow>? Outages = null)
{
    public IReadOnlyList<DemoWindow> RainWindows => Rain ?? [];

    public IReadOnlyList<DemoWindow> OutageWindows => Outages ?? [];
}

/// <summary>
/// The demo data for the exam (18 January 2027): one installation owned by Smukfest, which runs
/// each festival as three events at once, one per area (the festival site, the camping areas
/// Kærligheden and Boldbanerne). 3 running from the day of seeding until after the exam, 6 upcoming
/// (2027 and 2028) and 6 ended (2025 and 2026). The names of the areas are real; the layouts,
/// zones, capacities, dates and counts are made up. Only demo data: do not mistake it for facts.
/// <para>
/// The events differ on purpose, so every feature has something to show: send intervals from 10 s
/// to 10 minutes, 5 to 40 zones, zones with and without capacity, rectangles and polygons, and
/// zones that overlap (a stage and its front).
/// </para>
/// </summary>
public static class DemoCatalogue
{
    /// <summary>The centre of the festival site in Dyrehaven, Skanderborg (approximate).</summary>
    public const double SiteLatitude = 56.0315;

    public const double SiteLongitude = 9.9405;

    /// <summary>The running events end after the exam on 18 January 2027 (Danish time).</summary>
    public static readonly DateTime RunningEventsEnd = new DateTime(2027, 1, 21, 2, 0, 0);

    /// <summary>The festival site, about 1.5 × 0.9 km, with 40 zones.</summary>
    public static readonly DemoLayout FestivalSite = new DemoLayout(new DemoPoint(0, 0),
        Polygon((-700, -330), (-620, -400), (80, -480), (620, -400), (700, -330), (780, 60),
            (700, 330), (620, 400), (-150, 470), (-620, 400), (-700, 330), (-760, -60)),
        DemoRhythm.Festival,
        [
            new DemoZone("Bøgescenen", DemoZoneKind.Stage, Polygon((-400, -80), (-60, -80), (-20, 170), (-420, 170)), 25000, 0.40, Busiest: 0.95),
            new DemoZone("Stjernescenen", DemoZoneKind.Stage, Polygon((180, -40), (400, -40), (420, 150), (160, 150)), 12000, 0.18, Busiest: 1.04),
            new DemoZone("Indgang Syd", DemoZoneKind.Entrance, Rectangle(0, -320, 120, -250), 2000, 0.02),
            new DemoZone("Madtorvet Vest", DemoZoneKind.Food, Rectangle(-260, -300, -60, -170), 3000, 0.05),
            new DemoZone("Toiletter Midt", DemoZoneKind.Facility, Rectangle(-50, -160, -5, -100), 200, 0.004),
            new DemoZone("Grøn Scene", DemoZoneKind.Stage, Rectangle(-660, -300, -470, -140), 6000, 0.07),
            new DemoZone("Teltet", DemoZoneKind.Stage, Rectangle(480, -310, 640, -170), 3000, 0.05),
            new DemoZone("Hovedstrøget", DemoZoneKind.Path, Polygon((0, -320), (120, -320), (140, 0), (120, 320), (0, 320), (20, 0)), null, 0.06),
            new DemoZone("Madtorvet Øst", DemoZoneKind.Food, Rectangle(300, -200, 440, -70), 2500, 0.045),
            new DemoZone("Bøgebaren", DemoZoneKind.Bar, Rectangle(-420, -180, -300, -110), 900, 0.02),
            new DemoZone("Indgang Øst", DemoZoneKind.Entrance, Rectangle(600, -150, 680, -40), 1500, 0.015),
            new DemoZone("Førstehjælp Øst", DemoZoneKind.Facility, Rectangle(480, 70, 560, 130), 40, 0.0008),
            new DemoZone("Lyskæden", DemoZoneKind.Stage, Rectangle(470, 170, 660, 310), 4000, 0.05),
            new DemoZone("Ølteltet", DemoZoneKind.Bar, Rectangle(-680, 70, -580, 160), 1200, 0.025),
            new DemoZone("Bøgescenen – Front", DemoZoneKind.StageFront, Rectangle(-300, 100, -140, 170), 4000, 0.08),
            new DemoZone("Stjernebaren", DemoZoneKind.Bar, Rectangle(160, -140, 280, -70), 800, 0.018),
            new DemoZone("Klubscenen", DemoZoneKind.Stage, Rectangle(-380, 210, -240, 310), 1500, 0.03),
            new DemoZone("Toiletter Øst", DemoZoneKind.Facility, Rectangle(470, -150, 560, -90), 200, 0.004),
            new DemoZone("Indgang Vest", DemoZoneKind.Entrance, Rectangle(-680, -120, -600, -20), 1500, 0.015),
            new DemoZone("Chill Out", DemoZoneKind.Lounge, Rectangle(160, 190, 300, 300), 1500, 0.025),
            new DemoZone("Gadescenen", DemoZoneKind.Stage, Rectangle(150, -310, 280, -210), 1200, 0.025),
            new DemoZone("Toiletter Vest", DemoZoneKind.Facility, Rectangle(-680, 0, -620, 60), 150, 0.003),
            new DemoZone("Skovscenen", DemoZoneKind.Stage, Rectangle(-660, 170, -500, 310), 2500, 0.03),
            new DemoZone("Stjernescenen – Front", DemoZoneKind.StageFront, Rectangle(220, 90, 380, 150), 3000, 0.05),
            new DemoZone("VIP-området", DemoZoneKind.Lounge, Rectangle(320, 190, 440, 300), 800, 0.015),
            new DemoZone("Merchandise", DemoZoneKind.Facility, Rectangle(470, -60, 580, 40), 600, 0.012),
            new DemoZone("Silent Disco", DemoZoneKind.Stage, Rectangle(150, -200, 290, -145), 800, 0.02),
            new DemoZone("Cocktailbaren", DemoZoneKind.Bar, Rectangle(-200, 210, -100, 290), 600, 0.012),
            new DemoZone("Indgang Nord", DemoZoneKind.Entrance, Rectangle(0, 250, 120, 320), 1500, 0.012),
            new DemoZone("Førstehjælp Vest", DemoZoneKind.Facility, Rectangle(-600, 10, -560, 50), 40, 0.0008),
            new DemoZone("Teltet – Front", DemoZoneKind.StageFront, Rectangle(500, -240, 620, -170), 1000, 0.02),
            new DemoZone("Skovbaren", DemoZoneKind.Bar, Rectangle(-580, -120, -480, -30), 800, 0.012),
            new DemoZone("Familieområdet", DemoZoneKind.Lounge, Rectangle(-280, -160, -80, -90), 1000, 0.01),
            new DemoZone("Toiletter Nord", DemoZoneKind.Facility, Rectangle(-90, 200, -20, 290), 200, 0.004),
            new DemoZone("Udsigten", DemoZoneKind.Lounge, Rectangle(-560, 80, -430, 160), null, 0.01),
            new DemoZone("Kaffebaren", DemoZoneKind.Bar, Rectangle(-450, -300, -310, -220), 400, 0.008),
            new DemoZone("Garderoben", DemoZoneKind.Facility, Rectangle(600, 0, 680, 80), 300, 0.006),
            new DemoZone("Spillehallen", DemoZoneKind.Lounge, Rectangle(-470, 180, -390, 300), 600, 0.01),
            new DemoZone("Infoteltet", DemoZoneKind.Facility, Rectangle(-470, -100, -428, -20), 150, 0.003),
            new DemoZone("Pressecenter", DemoZoneKind.Facility, Rectangle(600, 100, 680, 150), 80, 0.0015)
        ]);

    /// <summary>The camping area Kærligheden south of the site, about 1.1 × 0.8 km, with 24 zones.</summary>
    public static readonly DemoLayout Kaerligheden = new DemoLayout(new DemoPoint(100, -950),
        Polygon((-520, -310), (-450, -370), (100, -400), (460, -360), (530, -290), (560, 40),
            (520, 310), (430, 370), (-80, 410), (-470, 360), (-530, 300), (-550, -20)),
        DemoRhythm.Camping,
        [
            new DemoZone("Indgang Kærligheden", DemoZoneKind.Entrance, Rectangle(320, -280, 480, -200), 1500, 0.03),
            new DemoZone("Camp A1", DemoZoneKind.Camp, Rectangle(-480, 140, -300, 260), 1100, 0.065),
            new DemoZone("Camp A2", DemoZoneKind.Camp, Rectangle(-280, 140, -100, 260), 1100, 0.065),
            new DemoZone("Kærlighedsbaren", DemoZoneKind.Bar, Rectangle(320, 140, 420, 260), 800, 0.03),
            new DemoZone("Bad & Toiletter", DemoZoneKind.Facility, Rectangle(320, -100, 480, -20), 400, 0.015),
            new DemoZone("Camp B1", DemoZoneKind.Camp, Rectangle(-480, 0, -300, 120), 1100, 0.065),
            new DemoZone("Camp B2", DemoZoneKind.Camp, Rectangle(-280, 0, -100, 120), 1100, 0.065),
            new DemoZone("Morgenscenen", DemoZoneKind.Stage, Polygon((320, 0), (480, 0), (480, 120), (400, 125), (320, 110)), 2000, 0.05),
            new DemoZone("Camp A3", DemoZoneKind.Camp, Rectangle(-80, 140, 100, 260), 1100, 0.065),
            new DemoZone("Camp C1", DemoZoneKind.Camp, Rectangle(-480, -140, -300, -20), 1000, 0.06),
            new DemoZone("Kiosken", DemoZoneKind.Food, Rectangle(320, -180, 400, -120), 300, 0.01),
            new DemoZone("Camp B3", DemoZoneKind.Camp, Rectangle(-80, 0, 100, 120), 1100, 0.065),
            new DemoZone("Camp A4", DemoZoneKind.Camp, Rectangle(120, 140, 300, 260), 900, 0.055),
            new DemoZone("Camp C2", DemoZoneKind.Camp, Rectangle(-280, -140, -100, -20), 1000, 0.06),
            new DemoZone("Førstehjælp Kærligheden", DemoZoneKind.Facility, Rectangle(430, 140, 480, 200), 30, 0.0008),
            new DemoZone("Camp B4", DemoZoneKind.Camp, Rectangle(120, 0, 300, 120), 900, 0.055),
            new DemoZone("Camp C3", DemoZoneKind.Camp, Rectangle(-80, -140, 100, -20), 1000, 0.06),
            new DemoZone("Toiletter K1", DemoZoneKind.Facility, Rectangle(410, -180, 480, -120), 150, 0.005),
            new DemoZone("Camp D1", DemoZoneKind.Camp, Rectangle(-480, -280, -300, -160), 900, 0.05),
            new DemoZone("Camp C4", DemoZoneKind.Camp, Rectangle(120, -140, 300, -20), 900, 0.05),
            new DemoZone("Camp D2", DemoZoneKind.Camp, Rectangle(-280, -280, -100, -160), 900, 0.05),
            new DemoZone("Infoteltet Kærligheden", DemoZoneKind.Facility, Rectangle(430, 210, 480, 260), 60, 0.002),
            new DemoZone("Camp D3", DemoZoneKind.Camp, Rectangle(-80, -280, 100, -160), null, 0.045),
            new DemoZone("Camp D4", DemoZoneKind.Camp, Rectangle(120, -280, 300, -160), null, 0.04)
        ]);

    /// <summary>The camping area Boldbanerne north of the site, about 0.8 × 0.6 km, with 12 zones.</summary>
    public static readonly DemoLayout Boldbanerne = new DemoLayout(new DemoPoint(-350, 820),
        Polygon((-370, -230), (-300, -290), (50, -300), (330, -260), (370, -200), (380, 180),
            (330, 260), (-100, 300), (-330, 260), (-375, 180), (-390, -60)),
        DemoRhythm.Camping,
        [
            new DemoZone("Bane 1", DemoZoneKind.Camp, Rectangle(-330, 0, -170, 200), 1400, 0.15),
            new DemoZone("Bane 2", DemoZoneKind.Camp, Rectangle(-150, 0, 10, 200), 1400, 0.15),
            new DemoZone("Indgang Boldbanerne", DemoZoneKind.Entrance, Rectangle(210, -200, 330, -120), 1000, 0.04),
            new DemoZone("Boldbaren", DemoZoneKind.Bar, Polygon((210, -20), (330, -20), (330, 80), (270, 95), (210, 80)), 700, 0.05),
            new DemoZone("Bane 3", DemoZoneKind.Camp, Rectangle(30, 0, 190, 200), 1400, 0.15),
            new DemoZone("Bane 4", DemoZoneKind.Camp, Rectangle(-330, -200, -170, -20), 1300, 0.13),
            new DemoZone("Toiletter B1", DemoZoneKind.Facility, Rectangle(210, -100, 265, -40), 120, 0.006),
            new DemoZone("Bane 5", DemoZoneKind.Camp, Rectangle(-150, -200, 10, -20), 1300, 0.13),
            new DemoZone("Kiosken Boldbanerne", DemoZoneKind.Food, Rectangle(210, 100, 265, 200), 250, 0.012),
            new DemoZone("Bane 6", DemoZoneKind.Camp, Rectangle(30, -200, 190, -20), null, 0.12),
            new DemoZone("Bad Boldbanerne", DemoZoneKind.Facility, Rectangle(275, -100, 330, -40), 150, 0.008),
            new DemoZone("Førstehjælp Boldbanerne", DemoZoneKind.Facility, Rectangle(275, 100, 330, 160), 25, 0.0008)
        ]);

    /// <summary>
    /// The 15 events, built relative to <paramref name="utcNow"/>: the running ones start at
    /// midnight (Danish time) on the day of seeding; the others are at fixed dates.
    /// </summary>
    public static IReadOnlyList<DemoEvent> Events(DateTime utcNow)
    {
        TimeZoneInfo danish = DanishTime();
        DateTime today = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utcNow, danish).Date, DateTimeKind.Unspecified);
        DateTime runningEnd = RunningEventsEnd;

        return
        [
            // Running: the three areas at once, from today until after the exam
            Create("Smukfest", FestivalSite, today, runningEnd, 30, 50000, 40),
            Create("Kærligheden", Kaerligheden, today, runningEnd.AddHours(10), 10, 18000, 24),
            Create("Boldbanerne", Boldbanerne, today, runningEnd.AddHours(10), 60, 9000, 12),

            // Ended: 2025, the first year with CrowdControl (few zones, long intervals), and 2026
            .. Year(2025, new DateTime(2025, 8, 2), rain: (6, 19.0, 20.5), outage: null, siteInterval: 60, kaerlighedenInterval: 120, boldbaneInterval: 300,
                sitePeak: 44000, kaerlighedenPeak: 14000, boldbanePeak: 7000, siteZones: 14, kaerlighedenZones: 8, boldbaneZones: 5,
                capacityFactor: 0.9),
            .. Year(2026, new DateTime(2026, 8, 1), rain: (7, 15.0, 16.67), outage: (5, 3.68, 3.88), siteInterval: 30, kaerlighedenInterval: 60, boldbaneInterval: 120,
                sitePeak: 49000, kaerlighedenPeak: 16500, boldbanePeak: 8500, siteZones: 36, kaerlighedenZones: 20, boldbaneZones: 10,
                capacityFactor: 1.0),

            // Upcoming: 2027 fully planned, 2028 only just started (few zones)
            .. Year(2027, new DateTime(2027, 7, 31), rain: null, outage: null, siteInterval: 15, kaerlighedenInterval: 30, boldbaneInterval: 60,
                sitePeak: 52000, kaerlighedenPeak: 18000, boldbanePeak: 9000, siteZones: 40, kaerlighedenZones: 24, boldbaneZones: 12,
                capacityFactor: 1.05),
            .. Year(2028, new DateTime(2028, 7, 29), rain: null, outage: null, siteInterval: 30, kaerlighedenInterval: 600, boldbaneInterval: 300,
                sitePeak: 52000, kaerlighedenPeak: 18000, boldbanePeak: 9000, siteZones: 5, kaerlighedenZones: 6, boldbaneZones: 5,
                capacityFactor: 1.05)
        ];

        // One year's festival: the camping areas open on the Saturday, the site on the Wednesday
        // after it; the site closes at 02:00 on the Monday, the camping areas at noon. Rain and an
        // outage are given as (days after the camping areas open, from hour, to hour), Danish time.
        IEnumerable<DemoEvent> Year(int year, DateTime campingOpens, (int Day, double From, double To)? rain,
            (int Day, double From, double To)? outage, int siteInterval, int kaerlighedenInterval,
            int boldbaneInterval, int sitePeak, int kaerlighedenPeak, int boldbanePeak, int siteZones,
            int kaerlighedenZones, int boldbaneZones, double capacityFactor)
        {
            DateTime campingStart = campingOpens.AddHours(10);
            DateTime siteStart = campingOpens.AddDays(4).AddHours(12);
            DateTime siteEnd = campingOpens.AddDays(9).AddHours(2);
            DateTime campingEnd = campingOpens.AddDays(9).AddHours(12);
            List<DemoWindow> rainWindows = rain is { } r ? [Window(campingOpens, r)] : [];
            List<DemoWindow> outageWindows = outage is { } o ? [Window(campingOpens, o)] : [];
            return
            [
                Create($"Smukfest {year}", FestivalSite, siteStart, siteEnd, siteInterval, sitePeak, siteZones, capacityFactor)
                    with { Rain = rainWindows, Outages = outageWindows },
                Create($"Smukfest {year} – Kærligheden", Kaerligheden, campingStart, campingEnd, kaerlighedenInterval,
                    kaerlighedenPeak, kaerlighedenZones, capacityFactor) with { Rain = rainWindows },
                Create($"Smukfest {year} – Boldbanerne", Boldbanerne, campingStart, campingEnd, boldbaneInterval,
                    boldbanePeak, boldbaneZones, capacityFactor) with { Rain = rainWindows }
            ];
        }

        DemoWindow Window(DateTime campingOpens, (int Day, double From, double To) window) => new DemoWindow(
            TimeZoneInfo.ConvertTimeToUtc(campingOpens.AddDays(window.Day).AddHours(window.From), danish),
            TimeZoneInfo.ConvertTimeToUtc(campingOpens.AddDays(window.Day).AddHours(window.To), danish));

        // Start and end are Danish time
        DemoEvent Create(string name, DemoLayout layout, DateTime start, DateTime end, int sendInterval, int peak,
            int zoneCount, double capacityFactor = 1.0) => new DemoEvent(name, layout,
            TimeZoneInfo.ConvertTimeToUtc(start, danish), TimeZoneInfo.ConvertTimeToUtc(end, danish), sendInterval, peak,
            layout.Zones.Take(zoneCount).Select(zone => zone with { Capacity = Scale(zone.Capacity, capacityFactor) }).ToList());
    }

    /// <summary>Europe/Copenhagen, or a fixed UTC+1 where the time zone database is missing.</summary>
    public static TimeZoneInfo DanishTime()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Danish time", TimeSpan.FromHours(1), "Danish time", "Danish time");
        }
    }

    // Small capacities (first aid, toilets) are kept as they are; others are rounded to 50
    private static int? Scale(int? capacity, double factor) => capacity switch
    {
        null => null,
        < 500 => capacity,
        _ => (int)Math.Round(capacity.Value * factor / 50) * 50
    };

    private static IReadOnlyList<DemoPoint> Polygon(params (double East, double North)[] corners) =>
        corners.Select(corner => new DemoPoint(corner.East, corner.North)).ToList();

    private static IReadOnlyList<DemoPoint> Rectangle(double west, double south, double east, double north) =>
        Polygon((west, south), (east, south), (east, north), (west, north));
}
