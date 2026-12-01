using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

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
}
