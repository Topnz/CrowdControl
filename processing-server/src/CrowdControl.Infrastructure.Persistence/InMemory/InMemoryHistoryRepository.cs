using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// <summary>Keeps history entries in memory for the lifetime of the Api (Persistence:Mode = InMemory).</summary>
public sealed class InMemoryHistoryRepository : IHistoryRepository
{
    private readonly object _lock = new();
    private readonly List<HistoryEntry> _eventEntries = [];
    private readonly List<ZoneHistoryEntry> _zoneEntries = [];

    public Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            _eventEntries.AddRange(eventEntries);
            _zoneEntries.AddRange(zoneEntries);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Deletes every history entry of a deleted event and of its zones (ID-35). Called by
    /// InMemoryEventRepository; in main-db ON DELETE CASCADE does the same.
    /// </summary>
    /// <returns>The number of deleted entries.</returns>
    public int DeleteForEvent(Guid eventId, IEnumerable<Guid> zoneIds)
    {
        HashSet<Guid> zones = zoneIds.ToHashSet();

        lock (_lock)
        {
            return _eventEntries.RemoveAll(entry => entry.EventId == eventId)
                   + _zoneEntries.RemoveAll(entry => zones.Contains(entry.ZoneId));
        }
    }

    /// <summary>
    /// Deletes the history of every zone that is not in <paramref name="existingZoneIds"/>, i.e. of
    /// deleted zones (ID-36). Called by InMemoryEventRepository; in main-db ON DELETE CASCADE does
    /// the same. The events' own history is kept.
    /// </summary>
    /// <returns>The number of deleted entries.</returns>
    public int DeleteZonesNotIn(IEnumerable<Guid> existingZoneIds)
    {
        HashSet<Guid> existing = existingZoneIds.ToHashSet();

        lock (_lock)
        {
            return _zoneEntries.RemoveAll(entry => !existing.Contains(entry.ZoneId));
        }
    }

    public Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            int deleted = _eventEntries.RemoveAll(entry => entry.Timestamp < cutoff)
                          + _zoneEntries.RemoveAll(entry => entry.Timestamp < cutoff);
            return Task.FromResult(deleted);
        }
    }
}
