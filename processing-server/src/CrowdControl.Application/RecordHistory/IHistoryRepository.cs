using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>Out-port: stores history entries (main-db via EF Core, or in memory).</summary>
public interface IHistoryRepository
{
    Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct);
}
