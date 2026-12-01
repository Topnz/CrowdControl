using CrowdControl.Application.RecordHistory;
using CrowdControl.Application.Tests.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// ID-39: history entries older than 24 months, and events that ended more than 24 months ago,
/// are deleted automatically; newer ones are kept.
/// </summary>
public class DeleteExpiredHistoryServiceTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeHistoryRepository _repository = new FakeHistoryRepository();
    private readonly FakeEventRepository _events = new FakeEventRepository();
    private readonly DeleteExpiredHistoryService _service;

    public DeleteExpiredHistoryServiceTests()
    {
        _service = new DeleteExpiredHistoryService(_repository, _events);
    }

    [Fact]
    public void CutoffFor_IsExactly24MonthsBeforeNow()
    {
        Assert.Equal(new DateTime(2024, 12, 1, 12, 0, 0, DateTimeKind.Utc), DeleteExpiredHistoryService.CutoffFor(Now));
    }

    [Fact]
    public async Task DeleteExpiredAsync_DeletesEntriesOlderThan24Months()
    {
        DateTime tooOld = Now.AddMonths(-24).AddSeconds(-1);
        _repository.Add(tooOld);

        ExpiredDataDeleted deleted = await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.Equal(2, deleted.HistoryEntries);
        Assert.Empty(_repository.EventEntries);
        Assert.Empty(_repository.ZoneEntries);
    }

    [Fact]
    public async Task DeleteExpiredAsync_KeepsEntriesExactly24MonthsOld()
    {
        _repository.Add(Now.AddMonths(-24));

        ExpiredDataDeleted deleted = await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.Equal(0, deleted.HistoryEntries);
        Assert.Single(_repository.EventEntries);
        Assert.Single(_repository.ZoneEntries);
    }

    [Fact]
    public async Task DeleteExpiredAsync_KeepsNewerEntries()
    {
        _repository.Add(Now.AddMonths(-23));
        _repository.Add(Now.AddMonths(-25));

        await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.Equal(Now.AddMonths(-23), Assert.Single(_repository.EventEntries).Timestamp);
        Assert.Equal(Now.AddMonths(-23), Assert.Single(_repository.ZoneEntries).Timestamp);
    }

    [Fact]
    public async Task DeleteExpiredAsync_DeletesEventsThatEndedMoreThan24MonthsAgo()
    {
        Event expired = await SaveEventEndingAsync("Gammel", Now.AddMonths(-24).AddSeconds(-1));

        ExpiredDataDeleted deleted = await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.Equal(1, deleted.Events);
        Assert.Null(await _events.GetEventAsync(expired.Id));
    }

    [Fact]
    public async Task DeleteExpiredAsync_KeepsEventsThatEndedExactly24MonthsAgo()
    {
        Event kept = await SaveEventEndingAsync("Grænse", Now.AddMonths(-24));

        ExpiredDataDeleted deleted = await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.Equal(0, deleted.Events);
        Assert.NotNull(await _events.GetEventAsync(kept.Id));
    }

    [Fact]
    public async Task DeleteExpiredAsync_KeepsEventsThatStartedLongAgoButEndedRecently()
    {
        // Counted from the end time, not the start time
        Event longEvent = new Event("Lang", Now.AddMonths(-30), Now.AddMonths(-23), 10, Area());
        await _events.SaveAsync(longEvent, CancellationToken.None);

        await _service.DeleteExpiredAsync(Now, CancellationToken.None);

        Assert.NotNull(await _events.GetEventAsync(longEvent.Id));
    }

    private async Task<Event> SaveEventEndingAsync(string name, DateTime endTime)
    {
        Event storedEvent = new Event(name, endTime.AddDays(-2), endTime, 10, Area());
        await _events.SaveAsync(storedEvent, CancellationToken.None);
        return storedEvent;
    }

    private static Boundary Area() => new Boundary(
    [
        new GeoPoint { Latitude = 55.000, Longitude = 12.000 },
        new GeoPoint { Latitude = 55.000, Longitude = 12.010 },
        new GeoPoint { Latitude = 55.010, Longitude = 12.010 },
        new GeoPoint { Latitude = 55.010, Longitude = 12.000 }
    ]);

    private sealed class FakeHistoryRepository : IHistoryRepository
    {
        public List<HistoryEntry> EventEntries { get; } = [];
        public List<ZoneHistoryEntry> ZoneEntries { get; } = [];

        // One event entry and one zone entry at the given time
        public void Add(DateTime timestamp)
        {
            EventEntries.Add(new HistoryEntry(Guid.NewGuid(), timestamp, 1));
            ZoneEntries.Add(new ZoneHistoryEntry(Guid.NewGuid(), timestamp, 1));
        }

        public Task SaveAsync(IReadOnlyList<HistoryEntry> eventEntries, IReadOnlyList<ZoneHistoryEntry> zoneEntries,
            CancellationToken ct) => throw new NotSupportedException("Not used by DeleteExpiredHistoryService");

        public Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct)
        {
            int deleted = EventEntries.RemoveAll(entry => entry.Timestamp < cutoff)
                          + ZoneEntries.RemoveAll(entry => entry.Timestamp < cutoff);
            return Task.FromResult(deleted);
        }
    }
}
