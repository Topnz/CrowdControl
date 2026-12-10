using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// <summary>Keeps history entries in memory for the lifetime of the Api (Persistence:Mode = InMemory).</summary>
public sealed class InMemoryHistoryRepository : IHistoryRepository
{
    private readonly object _lock = new();
    private readonly List<HistoryEntry> _eventEntries = [];
    private readonly List<ZoneHistoryEntry> _zoneEntries = [];

    /// <inheritdoc />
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

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Guid eventId, DateTime timestamp, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            return Task.FromResult(_eventEntries.Any(entry => entry.EventId == eventId && entry.Timestamp == timestamp));
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<HistoryEntry>> GetEventEntriesAsync(Guid eventId, DateTime from, DateTime to,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            IReadOnlyList<HistoryEntry> entries = EventRange(eventId, from, to).OrderBy(entry => entry.Timestamp).ToList();
            return Task.FromResult(entries);
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ZoneHistoryEntry>> GetZoneEntriesAsync(IReadOnlyCollection<Guid> zoneIds, DateTime from,
        DateTime to, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        HashSet<Guid> zones = zoneIds.ToHashSet();

        lock (_lock)
        {
            IReadOnlyList<ZoneHistoryEntry> entries = _zoneEntries
                .Where(entry => zones.Contains(entry.ZoneId) && entry.Timestamp >= from && entry.Timestamp < to)
                .OrderBy(entry => entry.Timestamp)
                .ToList();
            return Task.FromResult(entries);
        }
    }

    /// <inheritdoc />
    public Task<HistoryEntry?> GetEventPeakAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            return Task.FromResult(EventRange(eventId, from, to)
                .OrderByDescending(entry => entry.ParticipantCount)
                .ThenBy(entry => entry.Timestamp)
                .FirstOrDefault());
        }
    }

    /// <inheritdoc />
    public Task<ZoneHistoryEntry?> GetZonePeakAsync(Guid zoneId, DateTime from, DateTime to, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            return Task.FromResult(_zoneEntries
                .Where(entry => entry.ZoneId == zoneId && entry.Timestamp >= from && entry.Timestamp < to)
                .OrderByDescending(entry => entry.ParticipantCount)
                .ThenBy(entry => entry.Timestamp)
                .FirstOrDefault());
        }
    }

    // Call inside the lock
    private IEnumerable<HistoryEntry> EventRange(Guid eventId, DateTime from, DateTime to) =>
        _eventEntries.Where(entry => entry.EventId == eventId && entry.Timestamp >= from && entry.Timestamp < to);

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

    /// <inheritdoc />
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
