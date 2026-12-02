namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>How the number of participants follows the time of day.</summary>
public enum DemoRhythm
{
    /// <summary>Few in the morning, most in the evening and around midnight.</summary>
    Festival,

    /// <summary>Opening hours: busy around midday, almost empty at night.</summary>
    Expo,

    /// <summary>From late morning until late evening, busiest in the afternoon and evening.</summary>
    CityEvent
}

/// <summary>
/// The event's area as a rectangle: a centre and its size in metres. Approximate coordinates of
/// the real venue; the size and shape are made up.
/// </summary>
public sealed record DemoArea(double Latitude, double Longitude, double WidthMeters, double HeightMeters);

/// <summary>
/// A zone as a part of the event's rectangle: South/North and West/East are fractions from 0 to 1
/// of the area's height and width, so the zone always lies inside the area. Share is the part of
/// the event's participants that is usually in the zone.
/// </summary>
public sealed record DemoZone(string Name, double South, double North, double West, double East, int? Capacity, double Share);

/// <summary>
/// One event of the catalogue. Peak is the most participants in the whole area at once. The name
/// is a real Danish event; the area, zones, capacities and counts are made up.
/// </summary>
public sealed record DemoEvent(string Name, DemoArea Area, DemoRhythm Rhythm, int Peak, int SendIntervalSeconds, IReadOnlyList<DemoZone> Zones);

/// <summary>An event that is running when the data is seeded: it started HoursAgo and ends in HoursLeft.</summary>
public sealed record RunningDemoEvent(DemoEvent Event, int HoursAgo, int HoursLeft);

/// <summary>
/// An event held every year on about the same date, in Danish time: from StartHour on the first day
/// until EndHour on the last of Days days. Seeded as its last occurrence (ended) and, when Upcoming
/// is true, also as its next one.
/// </summary>
public sealed record AnnualDemoEvent(DemoEvent Event, int Month, int Day, int Days, int StartHour, int EndHour, bool Upcoming);

/// <summary>
/// The demo events <see cref="MainDbSeeder"/> puts in an empty main-db: 5 running, 10 upcoming and
/// 20 ended, at real venues in Denmark. Only development data: do not mistake the numbers for facts.
/// </summary>
public static class DemoCatalogue
{
    // Venues (approximate centres)
    private static readonly DemoArea BellaCenter = new DemoArea(55.6376, 12.5784, 520, 360);
    private static readonly DemoArea ForumKobenhavn = new DemoArea(55.6818, 12.5527, 150, 110);
    private static readonly DemoArea MchHerning = new DemoArea(56.1222, 8.9562, 480, 320);
    private static readonly DemoArea RoyalArena = new DemoArea(55.6257, 12.5755, 190, 150);
    private static readonly DemoArea OdenseHavn = new DemoArea(55.4078, 10.3865, 600, 300);

    public static readonly IReadOnlyList<RunningDemoEvent> Running =
    [
        new RunningDemoEvent(new DemoEvent("Boligmessen", BellaCenter, DemoRhythm.Expo, 12000, 60,
        [
            new DemoZone("Hal A", 0.05, 0.45, 0.05, 0.35, 3000, 0.22),
            new DemoZone("Hal B", 0.05, 0.45, 0.37, 0.67, 3000, 0.20),
            new DemoZone("Hal C", 0.05, 0.45, 0.69, 0.95, 2500, 0.18),
            new DemoZone("Foodcourt", 0.55, 0.80, 0.30, 0.70, 1200, 0.11),
            new DemoZone("Indgang Vest", 0.50, 0.95, 0.00, 0.12, null, 0.06)
        ]), HoursAgo: 28, HoursLeft: 30),
        new RunningDemoEvent(new DemoEvent("Copenhagen Tech Summit", ForumKobenhavn, DemoRhythm.Expo, 4000, 60,
        [
            new DemoZone("Main Stage", 0.40, 0.95, 0.05, 0.60, 2000, 0.48),
            new DemoZone("Expo Floor", 0.05, 0.38, 0.05, 0.95, 1500, 0.30),
            new DemoZone("Workshops", 0.40, 0.95, 0.62, 0.95, 400, 0.12)
        ]), HoursAgo: 5, HoursLeft: 30),
        new RunningDemoEvent(new DemoEvent("Foodexpo", MchHerning, DemoRhythm.Expo, 9000, 60,
        [
            new DemoZone("Hal J", 0.10, 0.50, 0.05, 0.45, 2500, 0.26),
            new DemoZone("Hal K", 0.10, 0.50, 0.55, 0.95, 2500, 0.24),
            new DemoZone("Smagezonen", 0.60, 0.90, 0.20, 0.50, 800, 0.10),
            new DemoZone("Kokkescenen", 0.60, 0.90, 0.55, 0.80, 600, 0.08)
        ]), HoursAgo: 52, HoursLeft: 8),
        new RunningDemoEvent(new DemoEvent("Copenhagen Games", RoyalArena, DemoRhythm.Expo, 6000, 30,
        [
            new DemoZone("Arena", 0.25, 0.80, 0.20, 0.80, 4500, 0.62),
            new DemoZone("Gaming Area", 0.82, 0.98, 0.05, 0.95, 900, 0.14),
            new DemoZone("Merch & Food", 0.02, 0.22, 0.10, 0.90, 600, 0.10)
        ]), HoursAgo: 30, HoursLeft: 40),
        new RunningDemoEvent(new DemoEvent("Odense Havnefest", OdenseHavn, DemoRhythm.CityEvent, 15000, 30,
        [
            new DemoZone("Havnescenen", 0.40, 0.80, 0.05, 0.30, 4000, 0.26),
            new DemoZone("Madmarkedet", 0.30, 0.70, 0.40, 0.65, 2500, 0.18),
            new DemoZone("Børneområdet", 0.10, 0.35, 0.70, 0.95, 1500, 0.08),
            new DemoZone("Kajen", 0.85, 1.00, 0.00, 1.00, null, 0.12)
        ]), HoursAgo: 7, HoursLeft: 52)
    ];

    public static readonly IReadOnlyList<AnnualDemoEvent> Annual =
    [
        // Seeded both as last year's (ended) and as the next one (upcoming)
        new AnnualDemoEvent(new DemoEvent("Roskilde Festival", new DemoArea(55.6175, 12.0790, 2200, 1500), DemoRhythm.Festival, 85000, 30,
        [
            new DemoZone("Orange Scene", 0.35, 0.60, 0.40, 0.62, 60000, 0.38),
            new DemoZone("Arena", 0.62, 0.78, 0.45, 0.60, 17000, 0.15),
            new DemoZone("Avalon", 0.20, 0.32, 0.30, 0.42, 8000, 0.06),
            new DemoZone("Apollo", 0.65, 0.80, 0.25, 0.38, 6000, 0.05),
            new DemoZone("Camping Øst", 0.10, 0.90, 0.75, 1.00, null, 0.20)
        ]), Month: 6, Day: 27, Days: 8, StartHour: 10, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Smukfest", new DemoArea(56.0315, 9.9405, 1500, 700), DemoRhythm.Festival, 50000, 30,
        [
            new DemoZone("Bøgescenerne", 0.25, 0.60, 0.15, 0.45, 20000, 0.36),
            new DemoZone("Stjernescenen", 0.15, 0.40, 0.60, 0.80, 6000, 0.10),
            new DemoZone("Teltet", 0.70, 0.85, 0.45, 0.60, 4000, 0.08),
            new DemoZone("Udsigten", 0.80, 1.00, 0.05, 0.25, null, 0.04)
        ]), Month: 8, Day: 5, Days: 5, StartHour: 12, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Northside", new DemoArea(56.1372, 10.1716, 650, 420), DemoRhythm.Festival, 35000, 30,
        [
            new DemoZone("Green Stage", 0.30, 0.75, 0.05, 0.45, 25000, 0.55),
            new DemoZone("Blue Stage", 0.40, 0.75, 0.55, 0.85, 6000, 0.14),
            new DemoZone("Food Market", 0.05, 0.25, 0.30, 0.70, 3000, 0.08)
        ]), Month: 6, Day: 4, Days: 3, StartHour: 14, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Tinderbox", new DemoArea(55.3905, 10.3665, 900, 600), DemoRhythm.Festival, 30000, 30,
        [
            new DemoZone("Tinderbox Stage", 0.40, 0.80, 0.10, 0.50, 22000, 0.52),
            new DemoZone("Gaia", 0.20, 0.45, 0.60, 0.85, 5000, 0.13),
            new DemoZone("Skoven", 0.70, 0.95, 0.60, 0.95, null, 0.10)
        ]), Month: 6, Day: 25, Days: 3, StartHour: 14, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Copenhell", new DemoArea(55.6935, 12.6115, 700, 400), DemoRhythm.Festival, 25000, 30,
        [
            new DemoZone("Helvíti", 0.35, 0.80, 0.05, 0.45, 18000, 0.50),
            new DemoZone("Hades", 0.40, 0.75, 0.55, 0.80, 6000, 0.17),
            new DemoZone("Pandæmonium", 0.05, 0.30, 0.60, 0.85, 3000, 0.08),
            new DemoZone("Biergarten", 0.05, 0.30, 0.10, 0.40, 2000, 0.07)
        ]), Month: 6, Day: 17, Days: 4, StartHour: 12, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Folkemødet", new DemoArea(55.2775, 14.8000, 900, 500), DemoRhythm.CityEvent, 40000, 60,
        [
            new DemoZone("Havnen", 0.60, 1.00, 0.30, 0.70, null, 0.25),
            new DemoZone("Folkemødescenen", 0.30, 0.55, 0.40, 0.60, 3000, 0.07),
            new DemoZone("Teltbyen", 0.05, 0.50, 0.05, 0.35, null, 0.22),
            new DemoZone("Kirkepladsen", 0.20, 0.40, 0.70, 0.90, 1500, 0.04)
        ]), Month: 6, Day: 11, Days: 3, StartHour: 9, EndHour: 22, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Distortion", new DemoArea(55.6890, 12.5560, 1300, 900), DemoRhythm.Festival, 60000, 30,
        [
            new DemoZone("Elmegade", 0.45, 0.60, 0.30, 0.55, 8000, 0.15),
            new DemoZone("Nørrebrogade", 0.20, 0.80, 0.60, 0.70, 15000, 0.22),
            new DemoZone("Sankt Hans Torv", 0.62, 0.75, 0.35, 0.50, 5000, 0.10)
        ]), Month: 6, Day: 2, Days: 5, StartHour: 14, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Aalborg Karneval", new DemoArea(57.0445, 9.9235, 1000, 700), DemoRhythm.CityEvent, 70000, 30,
        [
            new DemoZone("Kildeparken", 0.20, 0.60, 0.10, 0.50, 40000, 0.45),
            new DemoZone("Boulevarden", 0.60, 0.95, 0.40, 0.55, null, 0.20),
            new DemoZone("Jomfru Ane Gade", 0.70, 0.90, 0.60, 0.80, 6000, 0.08)
        ]), Month: 5, Day: 22, Days: 2, StartHour: 10, EndHour: 23, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Ferie for alle", MchHerning, DemoRhythm.Expo, 25000, 60,
        [
            new DemoZone("Hal A – Danmark", 0.10, 0.50, 0.05, 0.45, 7000, 0.28),
            new DemoZone("Hal B – Udlandet", 0.10, 0.50, 0.55, 0.95, 7000, 0.27),
            new DemoZone("Hal M – Camping", 0.60, 0.95, 0.10, 0.60, 5000, 0.18)
        ]), Month: 2, Day: 26, Days: 3, StartHour: 10, EndHour: 17, Upcoming: true),
        new AnnualDemoEvent(new DemoEvent("Bogforum", BellaCenter, DemoRhythm.Expo, 15000, 60,
        [
            new DemoZone("Den Røde Scene", 0.10, 0.40, 0.05, 0.35, 1500, 0.10),
            new DemoZone("Forlagsstande", 0.10, 0.45, 0.40, 0.95, 6000, 0.42),
            new DemoZone("Signeringsområdet", 0.55, 0.80, 0.30, 0.60, 1500, 0.12)
        ]), Month: 11, Day: 13, Days: 3, StartHour: 10, EndHour: 18, Upcoming: true),

        // Only last year's
        new AnnualDemoEvent(new DemoEvent("Aarhus Festuge", new DemoArea(56.1530, 10.2050, 1100, 800), DemoRhythm.CityEvent, 30000, 30,
        [
            new DemoZone("Rådhusparken", 0.30, 0.55, 0.20, 0.45, 8000, 0.25),
            new DemoZone("Domkirkepladsen", 0.60, 0.75, 0.55, 0.70, 3000, 0.10),
            new DemoZone("Aarhus Å", 0.45, 0.55, 0.45, 0.95, null, 0.15)
        ]), Month: 8, Day: 28, Days: 10, StartHour: 10, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Kulturnatten", new DemoArea(55.6790, 12.5770, 1400, 1000), DemoRhythm.CityEvent, 80000, 30,
        [
            new DemoZone("Christiansborg", 0.20, 0.40, 0.30, 0.50, 6000, 0.07),
            new DemoZone("Strøget", 0.45, 0.55, 0.10, 0.70, null, 0.18),
            new DemoZone("Rundetårn", 0.65, 0.72, 0.40, 0.47, 500, 0.01)
        ]), Month: 10, Day: 9, Days: 1, StartHour: 17, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Copenhagen Pride", new DemoArea(55.6757, 12.5690, 500, 350), DemoRhythm.CityEvent, 40000, 30,
        [
            new DemoZone("Rådhuspladsen", 0.30, 0.75, 0.30, 0.75, 25000, 0.60),
            new DemoZone("Pride Square Scenen", 0.40, 0.60, 0.05, 0.25, 4000, 0.08)
        ]), Month: 8, Day: 15, Days: 1, StartHour: 11, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Tønder Festival", new DemoArea(54.9375, 8.8680, 600, 400), DemoRhythm.Festival, 15000, 30,
        [
            new DemoZone("Telt 1", 0.40, 0.75, 0.10, 0.45, 5000, 0.30),
            new DemoZone("Telt 2", 0.40, 0.75, 0.55, 0.85, 3000, 0.18),
            new DemoZone("Visemøllen", 0.05, 0.25, 0.40, 0.60, 800, 0.05)
        ]), Month: 8, Day: 27, Days: 4, StartHour: 12, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Skagen Festival", new DemoArea(57.7220, 10.5870, 500, 350), DemoRhythm.Festival, 10000, 30,
        [
            new DemoZone("Havnescenen", 0.50, 0.90, 0.20, 0.60, 5000, 0.40),
            new DemoZone("Kirkepladsen", 0.10, 0.35, 0.60, 0.85, 1500, 0.12)
        ]), Month: 7, Day: 2, Days: 3, StartHour: 14, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Jelling Musikfestival", new DemoArea(55.7485, 9.4180, 900, 600), DemoRhythm.Festival, 30000, 30,
        [
            new DemoZone("Store Scene", 0.40, 0.80, 0.20, 0.55, 20000, 0.50),
            new DemoZone("Teltscenen", 0.20, 0.40, 0.60, 0.80, 4000, 0.12),
            new DemoZone("Campingområdet", 0.00, 0.30, 0.00, 0.40, null, 0.15)
        ]), Month: 5, Day: 28, Days: 4, StartHour: 12, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Heartland", new DemoArea(55.1765, 10.4890, 800, 550), DemoRhythm.Festival, 15000, 30,
        [
            new DemoZone("Heartland Stage", 0.40, 0.80, 0.10, 0.50, 10000, 0.50),
            new DemoZone("Talks", 0.20, 0.35, 0.60, 0.80, 1200, 0.07),
            new DemoZone("Slotshaven", 0.55, 0.95, 0.60, 0.95, null, 0.12)
        ]), Month: 6, Day: 18, Days: 3, StartHour: 11, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Langelandsfestival", new DemoArea(54.9440, 10.7150, 900, 600), DemoRhythm.Festival, 25000, 30,
        [
            new DemoZone("Store Scene", 0.40, 0.80, 0.20, 0.60, 18000, 0.55),
            new DemoZone("Børneland", 0.05, 0.30, 0.65, 0.90, 2000, 0.08)
        ]), Month: 7, Day: 25, Days: 6, StartHour: 12, EndHour: 23, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Odense Blomsterfestival", new DemoArea(55.3960, 10.3885, 700, 500), DemoRhythm.CityEvent, 20000, 60,
        [
            new DemoZone("Flakhaven", 0.40, 0.60, 0.40, 0.60, 3000, 0.14),
            new DemoZone("Kongens Have", 0.70, 0.95, 0.20, 0.50, 4000, 0.15),
            new DemoZone("Vestergade", 0.45, 0.55, 0.00, 0.40, null, 0.12)
        ]), Month: 8, Day: 13, Days: 4, StartHour: 9, EndHour: 20, Upcoming: false),
        new AnnualDemoEvent(new DemoEvent("Vig Festival", new DemoArea(55.8470, 11.5860, 600, 400), DemoRhythm.Festival, 10000, 30,
        [
            new DemoZone("Hovedscenen", 0.40, 0.80, 0.20, 0.60, 8000, 0.55),
            new DemoZone("Ølteltet", 0.10, 0.30, 0.60, 0.85, 1200, 0.10)
        ]), Month: 7, Day: 16, Days: 3, StartHour: 14, EndHour: 23, Upcoming: false)
    ];
}
