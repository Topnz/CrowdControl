using System.Collections.Concurrent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// <summary>Keeps history entries in memory for the lifetime of the Api (Persistence:Mode = InMemory).</summary>
public sealed class InMemoryHistoryRepository : IHistoryRepository
{
    private readonly ConcurrentQueue<HistoryEntry> _eventEntries = new();
    private readonly ConcurrentQueue<ZoneHistoryEntry> _zoneEntries = new();

    public IReadOnlyCollection<HistoryEntry> EventEntries => _eventEntries;
    public IReadOnlyCollection<ZoneHistoryEntry> ZoneEntries => _zoneEntries;

    public Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        foreach (HistoryEntry entry in eventEntries)
        {
            _eventEntries.Enqueue(entry);
        }
        foreach (ZoneHistoryEntry entry in zoneEntries)
        {
            _zoneEntries.Enqueue(entry);
        }
        return Task.CompletedTask;
    }
}
