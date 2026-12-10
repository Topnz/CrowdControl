using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace CrowdControl.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty main-db with the demo data for the exam: the Smukfest events of
/// <see cref="DemoCatalogue"/> (3 running, 6 upcoming and 6 ended) with their zones, and history
/// entries for the time that has passed, made up by <see cref="DemoHistory"/> as the real recorder
/// stores them (once per send interval). Runs only when the events table is empty, so it seeds
/// once and never touches real data. All data is built through the domain, so it follows the same
/// rules as data created through the Api (zones inside the area, unique names, ...). The organizer
/// account is not seeded here: it is created at startup from configuration (OrganizerAccountSeeder,
/// CLAUDE.md §9.15).
/// </summary>
public static class MainDbSeeder
{
    /// <summary>Adds the demo events, their zones and their history if main-db has no events.</summary>
    /// <returns>True if demo data was added, false if main-db already had events.</returns>
    public static async Task<bool> SeedIfEmptyAsync(MainDbContext db, DateTime utcNow, ILogger? logger, CancellationToken ct)
    {
        if (await db.Events.AnyAsync(ct))
        {
            return false;
        }

        DemoData data = CreateDemoData(utcNow);
        logger?.LogInformation("Seeding main-db with {Events} demo events, {Entries} history entries and {ZoneEntries} zone history entries; this takes a while",
            data.Events.Count, data.HistoryEntries.Count, data.ZoneHistoryEntries.Count);

        // All or nothing: if seeding fails, main-db stays empty and is seeded at the next start
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(ct);
        db.Events.AddRange(data.Events.Select(seededEvent => seededEvent.ToRecord()));
        await db.SaveChangesAsync(ct);

        // About a million rows: binary COPY, as EF Core would send them in many small batches
        NpgsqlConnection connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (NpgsqlBinaryImporter importer = await connection.BeginBinaryImportAsync(
            "COPY history_entries (event_id, timestamp, participant_count) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (HistoryEntry entry in data.HistoryEntries)
            {
                await WriteRowAsync(importer, entry.EventId, entry.Timestamp, entry.ParticipantCount, ct);
            }
            await importer.CompleteAsync(ct);
        }
        logger?.LogInformation("Seeded the history entries; now the zone history entries");
        await using (NpgsqlBinaryImporter importer = await connection.BeginBinaryImportAsync(
            "COPY zone_history_entries (zone_id, timestamp, participant_count) FROM STDIN (FORMAT BINARY)", ct))
        {
            foreach (ZoneHistoryEntry entry in data.ZoneHistoryEntries)
            {
                await WriteRowAsync(importer, entry.ZoneId, entry.Timestamp, entry.ParticipantCount, ct);
            }
            await importer.CompleteAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return true;
    }

    private static async Task WriteRowAsync(NpgsqlBinaryImporter importer, Guid ownerId, DateTime timestamp, int count,
        CancellationToken ct)
    {
        await importer.StartRowAsync(ct);
        await importer.WriteAsync(ownerId, NpgsqlDbType.Uuid, ct);
        await importer.WriteAsync(timestamp, NpgsqlDbType.TimestampTz, ct);
        await importer.WriteAsync(count, NpgsqlDbType.Integer, ct);
    }

    /// <summary>
    /// Builds the demo data relative to <paramref name="utcNow"/> (see <see cref="DemoCatalogue.Events"/>).
    /// Deterministic apart from the generated IDs, so the tests can check it without a database.
    /// </summary>
    public static DemoData CreateDemoData(DateTime utcNow)
    {
        TimeZoneInfo danish = DemoCatalogue.DanishTime();
        List<Event> events = [];
        List<HistoryEntry> history = [];
        List<ZoneHistoryEntry> zoneHistory = [];

        foreach (DemoEvent template in DemoCatalogue.Events(utcNow))
        {
            Event seeded = CreateEvent(template);
            events.Add(seeded);
            DemoHistory.Add(seeded, template, utcNow, danish, history, zoneHistory);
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
