using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Database;

/// <summary>
/// Stores and reads history entries in main-db (Persistence:Mode = Database). The reads use the
/// keys (event_id or zone_id, timestamp), so a range of one event or zone is an index range scan.
/// </summary>
public sealed class EfHistoryRepository(MainDbContext db) : IHistoryRepository
{
    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct)
    {
        db.HistoryEntries.AddRange(eventEntries);
        db.ZoneHistoryEntries.AddRange(zoneEntries);
        await db.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Guid eventId, DateTime timestamp, CancellationToken ct) =>
        db.HistoryEntries.AnyAsync(entry => entry.EventId == eventId && entry.Timestamp == timestamp, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<HistoryEntry>> GetEventEntriesAsync(Guid eventId, DateTime from, DateTime to,
        CancellationToken ct) =>
        await EventRange(eventId, from, to)
            .OrderBy(entry => entry.Timestamp)
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ZoneHistoryEntry>> GetZoneEntriesAsync(IReadOnlyCollection<Guid> zoneIds, DateTime from,
        DateTime to, CancellationToken ct) =>
        await db.ZoneHistoryEntries.AsNoTracking()
            .Where(entry => zoneIds.Contains(entry.ZoneId) && entry.Timestamp >= from && entry.Timestamp < to)
            .OrderBy(entry => entry.Timestamp)
            .ToListAsync(ct);

    /// <inheritdoc />
    public Task<HistoryEntry?> GetEventPeakAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct) =>
        EventRange(eventId, from, to)
            .OrderByDescending(entry => entry.ParticipantCount)
            .ThenBy(entry => entry.Timestamp)
            .FirstOrDefaultAsync(ct);

    /// <inheritdoc />
    public Task<ZoneHistoryEntry?> GetZonePeakAsync(Guid zoneId, DateTime from, DateTime to, CancellationToken ct) =>
        db.ZoneHistoryEntries.AsNoTracking()
            .Where(entry => entry.ZoneId == zoneId && entry.Timestamp >= from && entry.Timestamp < to)
            .OrderByDescending(entry => entry.ParticipantCount)
            .ThenBy(entry => entry.Timestamp)
            .FirstOrDefaultAsync(ct);

    // One DELETE per table, run directly in the database (uses the index on timestamp)
    /// <inheritdoc />
    public async Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct)
    {
        int zoneEntries = await db.ZoneHistoryEntries.Where(entry => entry.Timestamp < cutoff).ExecuteDeleteAsync(ct);
        int eventEntries = await db.HistoryEntries.Where(entry => entry.Timestamp < cutoff).ExecuteDeleteAsync(ct);
        return zoneEntries + eventEntries;
    }

    private IQueryable<HistoryEntry> EventRange(Guid eventId, DateTime from, DateTime to) =>
        db.HistoryEntries.AsNoTracking()
            .Where(entry => entry.EventId == eventId && entry.Timestamp >= from && entry.Timestamp < to);
}
