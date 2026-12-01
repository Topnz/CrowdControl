using CrowdControl.Application.RecordHistory;
using CrowdControl.Application.Tests.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// RecordHistoryService turns the window into HistoryEntry and ZoneHistoryEntry and saves them.
/// The zones come from the event repository, not from ingestion-server (ID-25, decision 9).
/// </summary>
public class RecordHistoryServiceTests
{
    private static readonly DateTime Timestamp = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly ParticipantCounter _counter = new ParticipantCounter();
    private readonly FakeHistoryRepository _repository = new FakeHistoryRepository();
    private readonly FakeEventRepository _events = new FakeEventRepository();
    private readonly RecordHistoryService _service;

    public RecordHistoryServiceTests()
    {
        _service = new RecordHistoryService(_counter, _repository, _events);
    }

    [Fact]
    public async Task RecordAsync_WithPositions_SavesEventAndZoneEntriesWithTheGivenTimestamp()
    {
        Event storedEvent = await SaveEventAsync();
        Zone zone = AddZone(storedEvent, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        _counter.Add(storedEvent.Id, Guid.NewGuid(), Point(55.002, 12.002));
        _counter.Add(storedEvent.Id, Guid.NewGuid(), Point(55.008, 12.008));

        int saved = await _service.RecordAsync(Timestamp, CancellationToken.None);

        Assert.Equal(1, saved);
        HistoryEntry eventEntry = Assert.Single(_repository.EventEntries);
        Assert.Equal(storedEvent.Id, eventEntry.EventId);
        Assert.Equal(Timestamp, eventEntry.Timestamp);
        Assert.Equal(2, eventEntry.ParticipantCount);
        ZoneHistoryEntry zoneEntry = Assert.Single(_repository.ZoneEntries);
        Assert.Equal(zone.Id, zoneEntry.ZoneId);
        Assert.Equal(Timestamp, zoneEntry.Timestamp);
        Assert.Equal(1, zoneEntry.ParticipantCount);
    }

    [Fact]
    public async Task RecordAsync_ZoneWithoutParticipants_SavesZeroForIt()
    {
        Event storedEvent = await SaveEventAsync();
        Zone zone = AddZone(storedEvent, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        _counter.Add(storedEvent.Id, Guid.NewGuid(), Point(55.008, 12.008));

        await _service.RecordAsync(Timestamp, CancellationToken.None);

        ZoneHistoryEntry zoneEntry = Assert.Single(_repository.ZoneEntries);
        Assert.Equal(zone.Id, zoneEntry.ZoneId);
        Assert.Equal(0, zoneEntry.ParticipantCount);
    }

    [Fact]
    public async Task RecordAsync_ZoneCreatedDuringTheWindow_IsCountedWithoutZoneIdsFromIngestion()
    {
        Event storedEvent = await SaveEventAsync();
        _counter.Add(storedEvent.Id, Guid.NewGuid(), Point(55.002, 12.002));
        // Created after the position arrived; ingestion-server never heard of it
        Zone zone = AddZone(storedEvent, "Ny zone", Rectangle(55.000, 55.005, 12.000, 12.005));

        await _service.RecordAsync(Timestamp, CancellationToken.None);

        ZoneHistoryEntry zoneEntry = Assert.Single(_repository.ZoneEntries);
        Assert.Equal(zone.Id, zoneEntry.ZoneId);
        Assert.Equal(1, zoneEntry.ParticipantCount);
    }

    [Fact]
    public async Task RecordAsync_EventNotInRepository_IsSkippedAndTheOthersAreSaved()
    {
        Event storedEvent = await SaveEventAsync();
        _counter.Add(storedEvent.Id, Guid.NewGuid(), Point(55.002, 12.002));
        _counter.Add(Guid.NewGuid(), Guid.NewGuid(), Point(55.002, 12.002));

        int saved = await _service.RecordAsync(Timestamp, CancellationToken.None);

        Assert.Equal(1, saved);
        Assert.Equal(storedEvent.Id, Assert.Single(_repository.EventEntries).EventId);
    }

    [Fact]
    public async Task RecordAsync_OnlyUnknownEvents_SavesNothing()
    {
        _counter.Add(Guid.NewGuid(), Guid.NewGuid(), Point(55.002, 12.002));

        int saved = await _service.RecordAsync(Timestamp, CancellationToken.None);

        Assert.Equal(0, saved);
        Assert.Equal(0, _repository.SaveCalls);
    }

    [Fact]
    public async Task RecordAsync_NoPositionsInWindow_SavesNothing()
    {
        int saved = await _service.RecordAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(0, saved);
        Assert.Equal(0, _repository.SaveCalls);
    }

    private async Task<Event> SaveEventAsync()
    {
        Event newEvent = new Event("Roskilde", Timestamp.AddHours(-1), Timestamp.AddHours(12), 10,
            Rectangle(55.000, 55.010, 12.000, 12.010));
        await _events.SaveAsync(newEvent, CancellationToken.None);
        return newEvent;
    }

    private static Zone AddZone(Event target, string name, Boundary boundary)
    {
        Zone zone = new Zone(Guid.NewGuid(), name, boundary);
        target.AddZone(zone);
        return zone;
    }

    private static GeoPoint Point(double latitude, double longitude) =>
        new GeoPoint { Latitude = latitude, Longitude = longitude };

    private static Boundary Rectangle(double south, double north, double west, double east) => new Boundary(
    [
        Point(south, west),
        Point(south, east),
        Point(north, east),
        Point(north, west)
    ]);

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
