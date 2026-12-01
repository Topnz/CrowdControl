using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Database;

/// <summary>Stores history entries in main-db (Persistence:Mode = Database).</summary>
public sealed class EfHistoryRepository(MainDbContext db) : IHistoryRepository
{
    public async Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct)
    {
        db.HistoryEntries.AddRange(eventEntries);
        db.ZoneHistoryEntries.AddRange(zoneEntries);
        await db.SaveChangesAsync(ct);
    }

    // One DELETE per table, run directly in the database (uses the index on timestamp)
    public async Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct)
    {
        int zoneEntries = await db.ZoneHistoryEntries.Where(entry => entry.Timestamp < cutoff).ExecuteDeleteAsync(ct);
        int eventEntries = await db.HistoryEntries.Where(entry => entry.Timestamp < cutoff).ExecuteDeleteAsync(ct);
        return zoneEntries + eventEntries;
    }
}
