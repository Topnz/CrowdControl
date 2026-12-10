using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty main-db with demo data, so the dashboard and History have something
/// to show: the events of <see cref="DemoCatalogue"/> (5 running, 10 upcoming and 20 ended, at
/// real venues in Denmark) with their zones, and history entries for the time that has passed.
/// Runs only when the events table is empty, so it seeds once and never touches real data. All
/// data is built through the domain, so it follows the same rules as data created through the Api
/// (zones inside the area, unique names, ...). The organizer account is not seeded here: it is
/// created at startup from configuration (OrganizerAccountSeeder, CLAUDE.md §9.15).
/// </summary>
public static class MainDbSeeder
{
    /// <summary>
    /// Minutes between two seeded history entries. The Api stores one per send interval; demo data
    /// uses a longer step to stay small.
    /// </summary>
    public const int HistoryStepMinutes = 5;

    // How busy each kind of event is in each hour of the day (Danish time), as a share of its peak
    private static readonly double[] FestivalActivity =
    [
        0.80, 0.65, 0.40, 0.18, 0.08, 0.05, 0.05, 0.06, 0.10, 0.15, 0.22, 0.30,
        0.38, 0.45, 0.52, 0.58, 0.64, 0.70, 0.78, 0.86, 0.94, 1.00, 1.00, 0.92
    ];

    private static readonly double[] ExpoActivity =
    [
        0.01, 0.01, 0.01, 0.01, 0.01, 0.01, 0.02, 0.05, 0.20, 0.55, 0.80, 0.95,
        1.00, 0.95, 0.90, 0.80, 0.65, 0.40, 0.15, 0.05, 0.02, 0.01, 0.01, 0.01
    ];

    private static readonly double[] CityEventActivity =
    [
        0.20, 0.10, 0.05, 0.02, 0.02, 0.02, 0.03, 0.05, 0.10, 0.20, 0.35, 0.50,
        0.62, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 1.00, 0.95, 0.80, 0.60, 0.40
    ];

    /// <summary>Adds the demo events, their zones and their history if main-db has no events.</summary>
    /// <returns>True if demo data was added, false if main-db already had events.</returns>
    public static async Task<bool> SeedIfEmptyAsync(MainDbContext db, DateTime utcNow, CancellationToken ct)
    {
        if (await db.Events.AnyAsync(ct))
        {
            return false;
        }

        DemoData data = CreateDemoData(utcNow);
        // About 100,000 history rows: no need to track changes while adding them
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
    /// Builds the demo data relative to <paramref name="utcNow"/>: the running events around now,
    /// each annual event at its last occurrence that has ended and, for some, at its next one.
    /// Deterministic apart from the generated IDs, so the tests can check it without a database.
    /// </summary>
    public static DemoData CreateDemoData(DateTime utcNow)
    {
        // Whole minutes, so the timestamps look like the recorder's
        DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        DateTime thisHour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc);
        TimeZoneInfo danish = DanishTime();
        Random random = new Random(42);
        List<Event> events = [];
        List<HistoryEntry> history = [];
        List<ZoneHistoryEntry> zoneHistory = [];

        foreach (RunningDemoEvent running in DemoCatalogue.Running)
        {
            Add(running.Event, running.Event.Name, thisHour.AddHours(-running.HoursAgo), thisHour.AddHours(running.HoursLeft));
        }

        foreach (AnnualDemoEvent annual in DemoCatalogue.Annual)
        {
            // The last occurrence that has ended: this year's, or last year's if this year's has not ended
            (DateTime start, DateTime end) last = Occurrence(annual, now.Year, danish);
            if (last.end > now)
            {
                last = Occurrence(annual, now.Year - 1, danish);
            }
            Add(annual.Event, $"{annual.Event.Name} {TimeZoneInfo.ConvertTimeFromUtc(last.start, danish).Year}", last.start, last.end);

            if (annual.Upcoming)
            {
                // The next occurrence that has not started: this year's, or next year's
                (DateTime start, DateTime end) next = Occurrence(annual, now.Year, danish);
                if (next.start <= now)
                {
                    next = Occurrence(annual, now.Year + 1, danish);
                }
                Add(annual.Event, $"{annual.Event.Name} {TimeZoneInfo.ConvertTimeFromUtc(next.start, danish).Year}", next.start, next.end);
            }
        }

        return new DemoData(events, history, zoneHistory);

        void Add(DemoEvent template, string name, DateTime start, DateTime end)
        {
            Event seeded = CreateEvent(template, name, start, end);
            events.Add(seeded);
            AddHistory(seeded, template, now, danish, random, history, zoneHistory);
        }
    }

    private static Event CreateEvent(DemoEvent template, string name, DateTime start, DateTime end)
    {
        (double south, double north, double west, double east) = Bounds(template.Area);
        Event newEvent = new Event(name, start, end, template.SendIntervalSeconds, Rectangle(south, north, west, east));
        newEvent.AssignId(Guid.CreateVersion7());

        foreach (DemoZone zone in template.Zones)
        {
            newEvent.AddZone(new Zone(Guid.CreateVersion7(), zone.Name, Rectangle(
                Between(south, north, zone.South),
                Between(south, north, zone.North),
                Between(west, east, zone.West),
                Between(west, east, zone.East)), zone.Capacity));
        }

        return newEvent;
    }

    // One entry per step from the start until the end or now, whichever comes first. The count
    // follows the time of day for the event's rhythm, with some noise; every zone gets an entry
    // each step (also 0), never above the event's count, as the real history job does.
    private static void AddHistory(Event seeded, DemoEvent template, DateTime now, TimeZoneInfo danish, Random random,
        List<HistoryEntry> history, List<ZoneHistoryEntry> zoneHistory)
    {
        double[] activity = template.Rhythm switch
        {
            DemoRhythm.Festival => FestivalActivity,
            DemoRhythm.Expo => ExpoActivity,
            _ => CityEventActivity
        };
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

    // The occurrence in the given year, in Danish time, as UTC
    private static (DateTime Start, DateTime End) Occurrence(AnnualDemoEvent annual, int year, TimeZoneInfo danish)
    {
        DateTime firstDay = new DateTime(year, annual.Month, annual.Day, 0, 0, 0, DateTimeKind.Unspecified);
        DateTime start = firstDay.AddHours(annual.StartHour);
        DateTime end = firstDay.AddDays(annual.Days - 1).AddHours(annual.EndHour);
        return (TimeZoneInfo.ConvertTimeToUtc(start, danish), TimeZoneInfo.ConvertTimeToUtc(end, danish));
    }

    // Europe/Copenhagen, or a fixed UTC+1 where the time zone database is missing
    private static TimeZoneInfo DanishTime()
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

    // The area's rectangle in degrees: a degree of longitude is shorter than one of latitude in Denmark
    private static (double South, double North, double West, double East) Bounds(DemoArea area)
    {
        const double metersPerDegreeLatitude = 111_320;
        double halfHeight = area.HeightMeters / 2 / metersPerDegreeLatitude;
        double halfWidth = area.WidthMeters / 2 / (metersPerDegreeLatitude * Math.Cos(area.Latitude * Math.PI / 180));
        return (area.Latitude - halfHeight, area.Latitude + halfHeight, area.Longitude - halfWidth, area.Longitude + halfWidth);
    }

    // The point a fraction of the way from a to b; exactly a or b at 0 and 1, so a zone on the
    // area's edge is not pushed outside it by rounding
    private static double Between(double a, double b, double fraction) =>
        fraction <= 0 ? a : fraction >= 1 ? b : a + fraction * (b - a);

    // Between 0.9 and 1.1, so the curves do not look drawn with a ruler
    private static double Jitter(Random random) => 0.9 + random.NextDouble() * 0.2;

    private static Boundary Rectangle(double south, double north, double west, double east) => new Boundary(
    [
        new GeoPoint { Latitude = south, Longitude = west },
        new GeoPoint { Latitude = south, Longitude = east },
        new GeoPoint { Latitude = north, Longitude = east },
        new GeoPoint { Latitude = north, Longitude = west }
    ]);
}

/// <summary>The demo data <see cref="MainDbSeeder"/> adds to an empty main-db.</summary>
public sealed record DemoData(
    IReadOnlyList<Event> Events,
    IReadOnlyList<HistoryEntry> HistoryEntries,
    IReadOnlyList<ZoneHistoryEntry> ZoneHistoryEntries);
