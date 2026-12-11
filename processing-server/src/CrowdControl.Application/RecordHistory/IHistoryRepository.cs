using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Out-port: stores and reads history entries (main-db via EF Core, or in memory). Ranges are
/// half-open: <c>from</c> is included and <c>to</c> is not, so an hour or a day does not overlap
/// the next (ID-37).
/// </summary>
public interface IHistoryRepository
{
    /// <summary>Saves the counts of one or more moments for events and their zones together.</summary>
    Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct);

    /// <summary>True if the event already has an entry at the timestamp (e.g. stored before a restart).</summary>
    Task<bool> ExistsAsync(Guid eventId, DateTime timestamp, CancellationToken ct);

    /// <summary>The event's entries in the range, oldest first.</summary>
    Task<IReadOnlyList<HistoryEntry>> GetEventEntriesAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>The entries of the given zones in the range, oldest first.</summary>
    Task<IReadOnlyList<ZoneHistoryEntry>> GetZoneEntriesAsync(IReadOnlyCollection<Guid> zoneIds, DateTime from, DateTime to,
        CancellationToken ct);

    /// <summary>The event's entry with the highest count in the range, the earliest if several; null without entries.</summary>
    Task<HistoryEntry?> GetEventPeakAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>The zone's entry with the highest count in the range, the earliest if several; null without entries.</summary>
    Task<ZoneHistoryEntry?> GetZonePeakAsync(Guid zoneId, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>
    /// Deletes event and zone history entries with a timestamp before <paramref name="cutoff"/>.
    /// Events that ended more than 24 months ago are deleted through IEventRepository.DeleteEndedBeforeAsync.
    /// </summary>
    /// <returns>The number of deleted entries (event and zone entries together).</returns>
    Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct);
}
