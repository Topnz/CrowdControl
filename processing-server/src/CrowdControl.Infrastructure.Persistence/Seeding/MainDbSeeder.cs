using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty main-db with the demo data for the exam: the Smukfest events of
/// <see cref="DemoCatalogue"/> (3 running, 6 upcoming and 6 ended) with their zones, and history
/// entries for the time that has passed. Runs only when the events table is empty, so it seeds
/// once and never touches real data. All data is built through the domain, so it follows the same
/// rules as data created through the Api (zones inside the area, unique names, ...). The organizer
/// account is not seeded here (it comes from configuration).
/// </summary>
public static class MainDbSeeder
{
    /// <summary>Minutes between two seeded history entries.</summary>
    public const int HistoryStepMinutes = 5;

    // How busy each kind of area is in each hour of the day (Danish time), as a share of its peak
    private static readonly double[] FestivalActivity =
    [
        0.80, 0.65, 0.40, 0.18, 0.08, 0.05, 0.05, 0.06, 0.10, 0.15, 0.22, 0.30,
        0.38, 0.45, 0.52, 0.58, 0.64, 0.70, 0.78, 0.86, 0.94, 1.00, 1.00, 0.92
    ];

    private static readonly double[] CampingActivity =
    [
        0.55, 0.70, 0.85, 0.95, 1.00, 1.00, 0.98, 0.95, 0.90, 0.85, 0.80, 0.70,
        0.60, 0.55, 0.50, 0.48, 0.45, 0.42, 0.38, 0.35, 0.32, 0.30, 0.33, 0.42
    ];

    /// <returns>True if demo data was added, false if main-db already had events.</returns>
    public static async Task<bool> SeedIfEmptyAsync(MainDbContext db, DateTime utcNow, CancellationToken ct)
    {
        if (await db.Events.AnyAsync(ct))
        {
            return false;
        }

        DemoData data = CreateDemoData(utcNow);
        // Many history rows: no need to track changes while adding them
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            db.Events.AddRange(data.Events.Select(seededEvent => seededEvent.ToRecord()));
            db.HistoryEntries.AddRange(data.HistoryEntries);
            db.ZoneHistoryEntries.AddRange(data.ZoneHistoryEntries);
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            db.ChangeTracker.AutoDetectChangesEnabled = true;
        }
        return true;
    }

    /// <summary>
    /// Builds the demo data relative to <paramref name="utcNow"/> (see <see cref="DemoCatalogue.Events"/>).
    /// Deterministic apart from the generated IDs, so the tests can check it without a database.
    /// </summary>
    public static DemoData CreateDemoData(DateTime utcNow)
    {
        // Whole minutes, so the timestamps look like the recorder's
        DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        TimeZoneInfo danish = DemoCatalogue.DanishTime();
        Random random = new Random(42);
        List<Event> events = [];
        List<HistoryEntry> history = [];
        List<ZoneHistoryEntry> zoneHistory = [];

        foreach (DemoEvent template in DemoCatalogue.Events(utcNow))
        {
            Event seeded = CreateEvent(template);
            events.Add(seeded);
            AddHistory(seeded, template, now, danish, random, history, zoneHistory);
        }

        return new DemoData(events, history, zoneHistory);
    }

    private static Event CreateEvent(DemoEvent template)
    {
        DemoLayout layout = template.Layout;
        Event newEvent = new Event(template.Name, template.StartTime, template.EndTime, template.SendIntervalSeconds,
            ToBoundary(layout, layout.Area));
        newEvent.AssignId(Guid.CreateVersion7());

        foreach (DemoZone zone in template.Zones)
        {
            newEvent.AddZone(new Zone(Guid.CreateVersion7(), zone.Name, ToBoundary(layout, zone.Area), zone.Capacity));
        }

        return newEvent;
    }

    // One entry per step from the start until the end or now, whichever comes first. The count
    // follows the time of day for the event's rhythm, with some noise; every zone gets an entry
    // each step (also 0), never above the event's count, as the real history job does.
    private static void AddHistory(Event seeded, DemoEvent template, DateTime now, TimeZoneInfo danish, Random random,
        List<HistoryEntry> history, List<ZoneHistoryEntry> zoneHistory)
    {
        double[] activity = template.Layout.Rhythm == DemoRhythm.Camping ? CampingActivity : FestivalActivity;
        DateTime last = seeded.EndTime < now ? seeded.EndTime : now;
        List<(Zone Zone, DemoZone Template)> zones = seeded.Zones
            .Select(zone => (zone, template.Zones.Single(candidate => candidate.Name == zone.Name)))
            .ToList();

        for (DateTime timestamp = seeded.StartTime.AddMinutes(HistoryStepMinutes); timestamp <= last;
             timestamp = timestamp.AddMinutes(HistoryStepMinutes))
        {
            double busy = activity[TimeZoneInfo.ConvertTimeFromUtc(timestamp, danish).Hour];
            int participants = (int)Math.Round(template.Peak * busy * Jitter(random));
            history.Add(new HistoryEntry(seeded.Id, timestamp, participants));

            foreach ((Zone zone, DemoZone zoneTemplate) in zones)
            {
                int inZone = Math.Min(participants, (int)Math.Round(participants * zoneTemplate.Share * Jitter(random)));
                zoneHistory.Add(new ZoneHistoryEntry(zone.Id, timestamp, inZone));
            }
        }
    }

    // Between 0.9 and 1.1, so the curves do not look drawn with a ruler
    private static double Jitter(Random random) => 0.9 + random.NextDouble() * 0.2;

    // Metres from the layout's centre to degrees: a degree of longitude is shorter than one of
    // latitude in Denmark
    private static Boundary ToBoundary(DemoLayout layout, IReadOnlyList<DemoPoint> area)
    {
        const double metersPerDegreeLatitude = 111_320;
        double metersPerDegreeLongitude = metersPerDegreeLatitude * Math.Cos(DemoCatalogue.SiteLatitude * Math.PI / 180);
        return new Boundary(area.Select(point => new GeoPoint
        {
            Latitude = DemoCatalogue.SiteLatitude + (layout.Centre.North + point.North) / metersPerDegreeLatitude,
            Longitude = DemoCatalogue.SiteLongitude + (layout.Centre.East + point.East) / metersPerDegreeLongitude
        }));
    }
}

/// <summary>The demo data <see cref="MainDbSeeder"/> adds to an empty main-db.</summary>
public sealed record DemoData(
    IReadOnlyList<Event> Events,
    IReadOnlyList<HistoryEntry> HistoryEntries,
    IReadOnlyList<ZoneHistoryEntry> ZoneHistoryEntries);
