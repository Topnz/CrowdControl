using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>Out-port: stores history entries (main-db via EF Core, or in memory).</summary>
public interface IHistoryRepository
{
    Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct);

    /// <summary>
    /// Deletes event and zone history entries with a timestamp before <paramref name="cutoff"/>.
    /// Events and zones are kept (ID-37 lists past events).
    /// </summary>
    /// <returns>The number of deleted entries (event and zone entries together).</returns>
    Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct);
}
