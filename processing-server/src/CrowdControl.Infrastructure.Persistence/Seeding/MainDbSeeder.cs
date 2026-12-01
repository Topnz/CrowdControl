using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty main-db with demo data, so the dashboard and history playback have something
/// to show: one running event, one upcoming and one that has ended, each with zones, and history
/// entries for the time that has passed. Runs only when the events table is empty, so it seeds
/// once and never touches real data. All data is built through the domain, so it follows the
/// same rules as data created through the Api (zones inside the area, unique names, ...).
/// The organizer account is not seeded here (separate to-do, the password must come from
/// configuration).
/// </summary>
public static class MainDbSeeder
{
    /// <summary>Minutes between two seeded history entries.</summary>
    public const int HistoryStepMinutes = 5;

    /// <returns>True if demo data was added, false if main-db already had events.</returns>
    public static async Task<bool> SeedIfEmptyAsync(MainDbContext db, DateTime utcNow, CancellationToken ct)
    {
        if (await db.Events.AnyAsync(ct))
        {
            return false;
        }

        DemoData data = CreateDemoData(utcNow);
        db.Events.AddRange(data.Events.Select(seededEvent => seededEvent.ToRecord()));
        db.HistoryEntries.AddRange(data.HistoryEntries);
        db.ZoneHistoryEntries.AddRange(data.ZoneHistoryEntries);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Builds the demo data relative to <paramref name="utcNow"/>. Deterministic apart from the
    /// generated IDs, so the tests can check it without a database.
    /// </summary>
    public static DemoData CreateDemoData(DateTime utcNow)
    {
        // Whole minutes, so the timestamps look like the recorder's
        DateTime now = new DateTime(utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerMinute, DateTimeKind.Utc);
        Random random = new Random(42);
        List<HistoryEntry> history = [];
        List<ZoneHistoryEntry> zoneHistory = [];

        // Running: started two hours ago, so history playback has data up to now
        Event running = CreateEvent("Roskilde Festival (demo)", now.AddHours(-2), now.AddDays(14), 10,
            Rectangle(55.6150, 55.6250, 12.0600, 12.0850));
        Zone orange = AddZone(running, "Orange Scene", Rectangle(55.6170, 55.6200, 12.0650, 12.0700), 500);
        // Reaches its capacity during the seeded period, so the 90 % mark and "over capacity" show
        Zone arena = AddZone(running, "Arena", Rectangle(55.6210, 55.6235, 12.0720, 12.0760), 300);
        Zone camping = AddZone(running, "Camping Øst", Rectangle(55.6160, 55.6240, 12.0780, 12.0840), null);
        AddHistory(running.Id, running.StartTime, now, peak: 1200, rising: true, random, history, zoneHistory,
            (orange, 0.30), (arena, 0.26), (camping, 0.20));

        // Upcoming: no history yet
        Event upcoming = CreateEvent("Smukfest (demo)", now.Date.AddDays(30).AddHours(12), now.Date.AddDays(33).AddHours(23), 15,
            Rectangle(56.0280, 56.0360, 9.9200, 9.9400));
        AddZone(upcoming, "Bøgescenen", Rectangle(56.0300, 56.0320, 9.9250, 9.9300), 2000);

        // Ended a week ago: a whole evening of history, rising and falling again
        DateTime pastStart = now.Date.AddDays(-7).AddHours(14);
        Event ended = CreateEvent("Distortion (demo)", pastStart, pastStart.AddHours(8), 10,
            Rectangle(55.6700, 55.6800, 12.5500, 12.5800));
        Zone street = AddZone(ended, "Gaden", Rectangle(55.6720, 55.6760, 12.5550, 12.5650), 3000);
        Zone stage = AddZone(ended, "Scene Syd", Rectangle(55.6710, 55.6740, 12.5700, 12.5780), 1500);
        AddHistory(ended.Id, ended.StartTime, ended.EndTime, peak: 5000, rising: false, random, history, zoneHistory,
            (street, 0.45), (stage, 0.25));

        return new DemoData([running, upcoming, ended], history, zoneHistory);
    }

    private static Event CreateEvent(string name, DateTime start, DateTime end, int sendInterval, Boundary area)
    {
        Event newEvent = new Event(name, start, end, sendInterval, area);
        newEvent.AssignId(Guid.CreateVersion7());
        return newEvent;
    }

    private static Zone AddZone(Event target, string name, Boundary boundary, int? capacity)
    {
        Zone zone = new Zone(Guid.CreateVersion7(), name, boundary, capacity);
        target.AddZone(zone);
        return zone;
    }

    // One entry per step from start to end. "rising" grows towards the peak at the end (an event
    // still running); otherwise the count rises to the peak halfway and falls again.
    private static void AddHistory(Guid eventId, DateTime start, DateTime end, int peak, bool rising, Random random,
        List<HistoryEntry> history, List<ZoneHistoryEntry> zoneHistory, params (Zone Zone, double Share)[] zones)
    {
        double totalMinutes = (end - start).TotalMinutes;
        for (DateTime timestamp = start.AddMinutes(HistoryStepMinutes); timestamp <= end;
             timestamp = timestamp.AddMinutes(HistoryStepMinutes))
        {
            double progress = (timestamp - start).TotalMinutes / totalMinutes;
            double shape = rising ? progress : Math.Sin(Math.PI * progress);
            int participants = (int)Math.Round(peak * shape * Jitter(random));
            history.Add(new HistoryEntry(eventId, timestamp, participants));

            foreach ((Zone zone, double share) in zones)
            {
                int inZone = Math.Min(participants, (int)Math.Round(participants * share * Jitter(random)));
                zoneHistory.Add(new ZoneHistoryEntry(zone.Id, timestamp, inZone));
            }
        }
    }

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
