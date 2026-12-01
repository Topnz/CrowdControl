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
