using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// Test fake of IHistoryRepository: keeps the entries in lists. Application.Tests must not
/// reference Persistence, so the in-memory repository from there is not used. Ranges are
/// half-open like the real repositories: from is included, to is not.
/// </summary>
internal sealed class FakeHistoryRepository : IHistoryRepository
{
    public List<HistoryEntry> EventEntries { get; } = [];
    public List<ZoneHistoryEntry> ZoneEntries { get; } = [];
    public int SaveCalls { get; private set; }

    public Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
        CancellationToken ct)
    {
        SaveCalls++;
        EventEntries.AddRange(eventEntries);
        ZoneEntries.AddRange(zoneEntries);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Guid eventId, DateTime timestamp, CancellationToken ct) =>
        Task.FromResult(EventEntries.Any(entry => entry.EventId == eventId && entry.Timestamp == timestamp));

    public Task<IReadOnlyList<HistoryEntry>> GetEventEntriesAsync(Guid eventId, DateTime from, DateTime to,
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<HistoryEntry>>(EventRange(eventId, from, to).OrderBy(entry => entry.Timestamp).ToList());

    public Task<IReadOnlyList<ZoneHistoryEntry>> GetZoneEntriesAsync(IReadOnlyCollection<Guid> zoneIds, DateTime from,
        DateTime to, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ZoneHistoryEntry>>(ZoneEntries
            .Where(entry => zoneIds.Contains(entry.ZoneId) && entry.Timestamp >= from && entry.Timestamp < to)
            .OrderBy(entry => entry.Timestamp)
            .ToList());

    public Task<HistoryEntry?> GetEventPeakAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct) =>
        Task.FromResult(EventRange(eventId, from, to)
            .OrderByDescending(entry => entry.ParticipantCount)
            .ThenBy(entry => entry.Timestamp)
            .FirstOrDefault());

    public Task<ZoneHistoryEntry?> GetZonePeakAsync(Guid zoneId, DateTime from, DateTime to, CancellationToken ct) =>
        Task.FromResult(ZoneEntries
            .Where(entry => entry.ZoneId == zoneId && entry.Timestamp >= from && entry.Timestamp < to)
            .OrderByDescending(entry => entry.ParticipantCount)
            .ThenBy(entry => entry.Timestamp)
            .FirstOrDefault());

    public Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct)
    {
        int deleted = EventEntries.RemoveAll(entry => entry.Timestamp < cutoff)
                      + ZoneEntries.RemoveAll(entry => entry.Timestamp < cutoff);
        return Task.FromResult(deleted);
    }

    private IEnumerable<HistoryEntry> EventRange(Guid eventId, DateTime from, DateTime to) =>
        EventEntries.Where(entry => entry.EventId == eventId && entry.Timestamp >= from && entry.Timestamp < to);
}
