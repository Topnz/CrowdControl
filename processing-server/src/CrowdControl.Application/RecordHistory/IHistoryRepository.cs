using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>Out-port: stores history entries (main-db via EF Core, or in memory).</summary>
public interface IHistoryRepository
{
    Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct);

    /// <summary>
    /// Deletes event and zone history entries with a timestamp before <paramref name="cutoff"/>.
    /// Events that ended more than 24 months ago are deleted through IEventRepository.DeleteEndedBeforeAsync.
    /// </summary>
    /// <returns>The number of deleted entries (event and zone entries together).</returns>
    Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct);
}
