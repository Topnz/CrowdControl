using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// RecordHistoryService turns the window's counts into HistoryEntry and ZoneHistoryEntry and saves them.
/// </summary>
public class RecordHistoryServiceTests
{
    private readonly ParticipantCounter _counter = new ParticipantCounter();
    private readonly FakeHistoryRepository _repository = new FakeHistoryRepository();
    private readonly RecordHistoryService _service;

    public RecordHistoryServiceTests()
    {
        _service = new RecordHistoryService(_counter, _repository);
    }

    [Fact]
    public async Task RecordAsync_WithCounts_SavesEventAndZoneEntriesWithTheGivenTimestamp()
    {
        Guid eventId = Guid.NewGuid();
        Guid zoneId = Guid.NewGuid();
        DateTime timestamp = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        _counter.Add(eventId, Guid.NewGuid(), [zoneId]);
        _counter.Add(eventId, Guid.NewGuid(), []);

        int saved = await _service.RecordAsync(timestamp, CancellationToken.None);

        Assert.Equal(1, saved);
        HistoryEntry eventEntry = Assert.Single(_repository.EventEntries);
        Assert.Equal(eventId, eventEntry.EventId);
        Assert.Equal(timestamp, eventEntry.Timestamp);
        Assert.Equal(2, eventEntry.ParticipantCount);
        ZoneHistoryEntry zoneEntry = Assert.Single(_repository.ZoneEntries);
        Assert.Equal(zoneId, zoneEntry.ZoneId);
        Assert.Equal(timestamp, zoneEntry.Timestamp);
        Assert.Equal(1, zoneEntry.ParticipantCount);
    }

    [Fact]
    public async Task RecordAsync_NoPositionsInWindow_SavesNothing()
    {
        int saved = await _service.RecordAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(0, saved);
        Assert.Equal(0, _repository.SaveCalls);
    }

    private sealed class FakeHistoryRepository : IHistoryRepository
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

        public Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct) =>
            throw new NotSupportedException("Not used by RecordHistoryService");
    }
}
