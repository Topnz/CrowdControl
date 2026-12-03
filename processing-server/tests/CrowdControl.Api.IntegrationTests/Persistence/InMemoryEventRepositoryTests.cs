using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.InMemory;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// InMemoryEventRepository.DeleteAsync (ID-35) removes the event's history and its zones' history,
/// like ON DELETE CASCADE in main-db, and leaves other events' history alone.
/// </summary>
public class InMemoryEventRepositoryTests
{
    private static readonly DateTime Now = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryHistoryRepository _history = new InMemoryHistoryRepository();
    private readonly InMemoryEventRepository _events;

    public InMemoryEventRepositoryTests()
    {
        _events = new InMemoryEventRepository(_history);
    }

    [Fact]
    public async Task DeleteAsync_EventWithHistory_DeletesTheEventAndItsHistoryOnly()
    {
        Event deleted = await SavedEventWithZoneAsync("Slettes");
        Event kept = await SavedEventWithZoneAsync("Bliver");
        await _history.SaveAsync(
            [new HistoryEntry(deleted.Id, Now, 10), new HistoryEntry(kept.Id, Now, 20)],
            [new ZoneHistoryEntry(deleted.Zones[0].Id, Now, 5), new ZoneHistoryEntry(kept.Zones[0].Id, Now, 7)],
            CancellationToken.None);

        bool result = await _events.DeleteAsync(deleted.Id, CancellationToken.None);

        Assert.True(result);
        Assert.Null(await _events.GetEventAsync(deleted.Id));
        Assert.NotNull(await _events.GetEventAsync(kept.Id));
        // The repository has no read method; deleting everything counts what was left: the kept
        // event's entry and its zone's entry
        Assert.Equal(2, await _history.DeleteOlderThanAsync(DateTime.MaxValue, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_UnknownEvent_ReturnsFalseAndKeepsAllHistory()
    {
        Event stored = await SavedEventWithZoneAsync("Bliver");
        await _history.SaveAsync([new HistoryEntry(stored.Id, Now, 10)], [], CancellationToken.None);

        bool result = await _events.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(result);
        Assert.Equal(1, await _history.DeleteOlderThanAsync(DateTime.MaxValue, CancellationToken.None));
    }

    private async Task<Event> SavedEventWithZoneAsync(string name)
    {
        Event newEvent = new Event(name, Now, Now.AddHours(12), 10, new Boundary(Square()));
        await _events.SaveAsync(newEvent, CancellationToken.None);
        newEvent.AddZone(new Zone(Guid.CreateVersion7(), "Scene", new Boundary(Square())));
        await _events.UpdateAsync(newEvent, CancellationToken.None);
        return newEvent;
    }

    private static List<GeoPoint> Square()
    {
        return
        [
            new GeoPoint { Latitude = 55.670, Longitude = 12.560 },
            new GeoPoint { Latitude = 55.680, Longitude = 12.560 },
            new GeoPoint { Latitude = 55.680, Longitude = 12.580 },
            new GeoPoint { Latitude = 55.670, Longitude = 12.580 }
        ];
    }
}
