using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.ManageEvent;

/// <summary>
/// EventService creates and saves events (ID-13), lists the events that have not ended yet,
/// which GET /events/active returns to ingestion-server, and lists every event for the
/// dashboard (GET /events, ID-24).
/// </summary>
public class EventServiceTests
{
    private readonly FakeEventRepository _repository = new FakeEventRepository();
    private readonly FakeEventChangePublisher _publisher = new FakeEventChangePublisher();
    private readonly FakeLiveEventMonitor _liveMonitor = new FakeLiveEventMonitor();
    private readonly EventService _service;

    public EventServiceTests()
    {
        _service = new EventService(_repository, _publisher, _liveMonitor);
    }

    [Fact]
    public async Task CreateAsync_ValidValues_SavesEventAndReturnsItWithId()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Roskilde", created.Name);
        Event saved = Assert.Single(_repository.Saved);
        Assert.Same(created, saved);
    }

    [Fact]
    public async Task CreateAsync_EndBeforeStart_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync("Roskilde", start, start.AddHours(-1), 10, Triangle(), CancellationToken.None));

        Assert.Empty(_repository.Saved);
    }

    [Fact]
    public async Task CreateAsync_EndInThePast_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(-5);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync("Roskilde 2020", start, start.AddDays(2), 10, Triangle(), CancellationToken.None));

        Assert.Equal("endTime", exception.ParamName);
        Assert.Empty(_repository.Saved);
    }

    // Creating an event while it is running is allowed; only the end has to be in the future
    [Fact]
    public async Task CreateAsync_StartedButNotEnded_IsSaved()
    {
        DateTime now = DateTime.UtcNow;

        Event created = await _service.CreateAsync("Running", now.AddHours(-1), now.AddHours(1), 10, Triangle(), CancellationToken.None);

        Assert.Same(created, Assert.Single(_repository.Saved));
    }

    [Fact]
    public async Task CreateAsync_TwoPoints_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle().Take(2), CancellationToken.None));

        Assert.Empty(_repository.Saved);
    }

    [Fact]
    public async Task CreateAsync_CancelledToken_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        CancellationToken cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), cancelled));

        Assert.Empty(_repository.Saved);
    }

    // Upcoming and running events are active; ingestion-server must know an event before it starts
    [Fact]
    public async Task GetActiveAsync_ReturnsUpcomingAndRunningButNotEndedEvents()
    {
        DateTime now = DateTime.UtcNow;
        // The service no longer creates ended events, so this one is saved directly
        Event ended = new Event("Ended", now.AddDays(-2), now.AddDays(-1), 10, new Boundary(Triangle()));
        await _repository.SaveAsync(ended, CancellationToken.None);
        Event running = await _service.CreateAsync("Running", now.AddHours(-1), now.AddHours(1), 10, Triangle(), CancellationToken.None);
        Event upcoming = await _service.CreateAsync("Upcoming", now.AddDays(1), now.AddDays(2), 10, Triangle(), CancellationToken.None);

        IReadOnlyList<Event> active = await _service.GetActiveAsync(CancellationToken.None);

        Assert.Equal(2, active.Count);
        Assert.Contains(running, active);
        Assert.Contains(upcoming, active);
        Assert.DoesNotContain(ended, active);
    }

    // The dashboard needs ended events too, for Past Events, and splits the list itself (ID-24)
    [Fact]
    public async Task GetAllAsync_ReturnsUpcomingRunningAndEndedEvents()
    {
        DateTime now = DateTime.UtcNow;
        Event ended = new Event("Ended", now.AddDays(-2), now.AddDays(-1), 10, new Boundary(Triangle()));
        await _repository.SaveAsync(ended, CancellationToken.None);
        Event running = await _service.CreateAsync("Running", now.AddHours(-1), now.AddHours(1), 10, Triangle(), CancellationToken.None);
        Event upcoming = await _service.CreateAsync("Upcoming", now.AddDays(1), now.AddDays(2), 10, Triangle(), CancellationToken.None);

        IReadOnlyList<Event> all = await _service.GetAllAsync(CancellationToken.None);

        Assert.Equal(3, all.Count);
        Assert.Contains(ended, all);
        Assert.Contains(running, all);
        Assert.Contains(upcoming, all);
    }

    [Fact]
    public async Task GetAllAsync_NoEvents_ReturnsEmptyList()
    {
        Assert.Empty(await _service.GetAllAsync(CancellationToken.None));
    }

    [Fact]
    public async Task EditAsync_ExistingEvent_UpdatesItAndKeepsIdAndZones()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", new Boundary(Triangle()));
        created.AddZone(zone);

        Event edited = await _service.EditAsync(created.Id, "Roskilde 2026", start.AddDays(1), start.AddDays(2), 30, Triangle(), CancellationToken.None);

        Assert.Same(created, edited);
        Assert.Equal("Roskilde 2026", edited.Name);
        Assert.Equal(30, edited.SendInterval);
        Assert.Same(zone, Assert.Single(edited.Zones));
        Assert.Same(edited, Assert.Single(_repository.Saved));
        Assert.Equal(1, _repository.UpdateCount);
    }

    [Fact]
    public async Task EditAsync_UnknownId_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.EditAsync(Guid.NewGuid(), "Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None));

        Assert.Empty(_repository.Saved);
        Assert.Equal(0, _repository.UpdateCount);
    }

    [Fact]
    public async Task EditAsync_EndBeforeStart_ThrowsAndKeepsTheEventAsItWas()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.EditAsync(created.Id, "Renamed", start, start.AddHours(-1), 10, Triangle(), CancellationToken.None));

        Assert.Equal("Roskilde", created.Name);
        Assert.Equal(start.AddHours(12), created.EndTime);
        Assert.Equal(0, _repository.UpdateCount);
    }

    // --- GetEventAsync ---

    [Fact]
    public async Task GetEventAsync_ExistingEvent_ReturnsIt()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        Event found = await _service.GetEventAsync(created.Id, CancellationToken.None);

        Assert.Same(created, found);
    }

    [Fact]
    public async Task GetEventAsync_UnknownId_ThrowsEventNotFound()
    {
        Guid unknownId = Guid.NewGuid();

        EventNotFoundException exception = await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.GetEventAsync(unknownId, CancellationToken.None));

        Assert.Equal(unknownId, exception.EventId);
    }

    // --- AddZoneAsync (ID-25) ---

    [Fact]
    public async Task AddZoneAsync_ZoneInsideTheEvent_GetsAnIdAndIsSavedWithTheEvent()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);

        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, zone.Id);
        Assert.Equal("Orange Scene", zone.Name);
        Assert.Same(zone, Assert.Single(created.Zones));
        Assert.Equal(1, _repository.UpdateCount);
        // The zone is part of what ingestion-server and the dashboard get from now on
        Event active = Assert.Single(await _service.GetActiveAsync(CancellationToken.None));
        Assert.Same(zone, Assert.Single(active.Zones));
    }

    [Fact]
    public async Task AddZoneAsync_WithCapacity_SavesTheCapacity()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);

        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), 500, CancellationToken.None);

        Assert.Equal(500, zone.Capacity);
        Assert.Equal(500, Assert.Single(created.Zones).Capacity);
    }

    [Fact]
    public async Task AddZoneAsync_TwoZones_GetDifferentIds()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);

        Zone first = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        Zone second = await _service.AddZoneAsync(created.Id, "Arena", Triangle(), null, CancellationToken.None);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, created.Zones.Count);
    }

    [Fact]
    public async Task AddZoneAsync_UnknownEvent_ThrowsEventNotFoundAndSavesNothing()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.AddZoneAsync(Guid.NewGuid(), "Orange Scene", Triangle(), null, CancellationToken.None));

        Assert.Equal(0, _repository.UpdateCount);
    }

    [Fact]
    public async Task AddZoneAsync_ZoneOutsideTheEvent_ThrowsWithAreaAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AddZoneAsync(created.Id, "Parkering", Square(), null, CancellationToken.None));

        Assert.Equal("area", exception.ParamName);
        Assert.Empty(created.Zones);
        Assert.Equal(0, _repository.UpdateCount);
    }

    // The edges of an event's area may not cross each other either (the same rule in Boundary)
    [Fact]
    public async Task CreateAsync_AreaShapedLikeABowTie_ThrowsWithAreaAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, BowTie(Square()), CancellationToken.None));

        Assert.Equal("area", exception.ParamName);
        Assert.Empty(await _service.GetActiveAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AddZoneAsync_ZoneShapedLikeABowTie_ThrowsWithAreaAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AddZoneAsync(created.Id, "Sløjfe", BowTie(Square()), null, CancellationToken.None));

        Assert.Equal("area", exception.ParamName);
        Assert.Empty(created.Zones);
        Assert.Equal(0, _repository.UpdateCount);
    }

    [Fact]
    public async Task AddZoneAsync_NameTaken_ThrowsWithName()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AddZoneAsync(created.Id, "orange scene", Triangle(), null, CancellationToken.None));

        Assert.Equal("name", exception.ParamName);
        Assert.Single(created.Zones);
    }

    // The same four corners with the last two swapped, so two edges cross in the middle
    // --- Publishing to ingestion-server (ID-23) ---

    [Fact]
    public async Task CreateAsync_ValidValues_PublishesCreatedWithTheSavedEvent()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        Event published = Assert.Single(_publisher.Created);
        Assert.Same(created, published);
        Assert.NotEqual(Guid.Empty, published.Id);
        Assert.Empty(_publisher.Updated);
    }

    [Fact]
    public async Task CreateAsync_Invalid_PublishesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync("Roskilde", start, start.AddHours(-1), 10, Triangle(), CancellationToken.None));

        Assert.Empty(_publisher.Created);
    }

    [Fact]
    public async Task EditAsync_ExistingEvent_PublishesUpdatedWithTheChangedEvent()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        await _service.EditAsync(created.Id, "Roskilde 2026", start, start.AddHours(24), 30, Triangle(), CancellationToken.None);

        Event published = Assert.Single(_publisher.Updated);
        Assert.Equal(created.Id, published.Id);
        Assert.Equal("Roskilde 2026", published.Name);
    }

    [Fact]
    public async Task EditAsync_Invalid_PublishesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.EditAsync(created.Id, "Renamed", start, start.AddHours(-1), 10, Triangle(), CancellationToken.None));

        Assert.Empty(_publisher.Updated);
    }

    [Fact]
    public async Task AddZoneAsync_ZoneInsideTheEvent_PublishesUpdatedWithTheNewZone()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        Event published = Assert.Single(_publisher.Updated);
        Assert.Equal(zone.Id, Assert.Single(published.Zones).Id);
    }

    [Fact]
    public async Task AddZoneAsync_NameTaken_PublishesOnlyTheFirstZone()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AddZoneAsync(created.Id, "orange scene", Triangle(), null, CancellationToken.None));

        Assert.Single(_publisher.Updated);
    }

    // --- Telling the live overview (ID-26) ---

    [Fact]
    public async Task AddZoneAsync_ZoneInsideTheEvent_GivesTheLiveOverviewTheEventWithTheNewZone()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        _liveMonitor.Changed.Clear();

        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        Event changed = Assert.Single(_liveMonitor.Changed);
        Assert.Equal(zone.Id, Assert.Single(changed.Zones).Id);
    }

    [Fact]
    public async Task CreateEditAndDeleteZone_EachGiveTheLiveOverviewTheChangedEvent()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        await _service.EditAsync(created.Id, "Roskilde 2026", start, start.AddHours(24), 30, Triangle(), CancellationToken.None);
        await _service.DeleteZoneAsync(created.Id, zone.Id, CancellationToken.None);

        Assert.Equal(4, _liveMonitor.Changed.Count);
        Assert.All(_liveMonitor.Changed, changed => Assert.Equal(created.Id, changed.Id));
        Assert.Empty(_liveMonitor.Changed[^1].Zones);
    }

    [Fact]
    public async Task AddZoneAsync_NameTaken_GivesTheLiveOverviewNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        _liveMonitor.Changed.Clear();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AddZoneAsync(created.Id, "orange scene", Triangle(), null, CancellationToken.None));

        Assert.Empty(_liveMonitor.Changed);
    }

    [Fact]
    public async Task DeleteAsync_ExistingEvent_TellsTheLiveOverview()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        await _service.DeleteAsync(created.Id, CancellationToken.None);

        Assert.Equal(created.Id, Assert.Single(_liveMonitor.Deleted));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_TellsTheLiveOverviewNothing()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.DeleteAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Empty(_liveMonitor.Deleted);
    }

    // --- Deleting an event (ID-35) ---

    [Fact]
    public async Task DeleteAsync_ExistingEvent_DeletesItAndPublishesDeleted()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        Event other = await _service.CreateAsync("Smukfest", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);

        await _service.DeleteAsync(created.Id, CancellationToken.None);

        Assert.Same(other, Assert.Single(_repository.Saved));
        Assert.Equal(created.Id, Assert.Single(_publisher.Deleted));
        await Assert.ThrowsAsync<EventNotFoundException>(() => _service.GetEventAsync(created.Id, CancellationToken.None));
    }

    // Decided 2026-12-03: ended events can be deleted too, with their history
    [Fact]
    public async Task DeleteAsync_EndedEvent_IsDeleted()
    {
        Event ended = new Event("Roskilde 2025", DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-9), 10, new Boundary(Triangle()));
        await _repository.SaveAsync(ended, CancellationToken.None);

        await _service.DeleteAsync(ended.Id, CancellationToken.None);

        Assert.Empty(_repository.Saved);
        Assert.Equal(ended.Id, Assert.Single(_publisher.Deleted));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ThrowsEventNotFoundAndPublishesNothing()
    {
        Guid unknownId = Guid.NewGuid();

        EventNotFoundException exception = await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.DeleteAsync(unknownId, CancellationToken.None));

        Assert.Contains(unknownId.ToString(), exception.Message);
        Assert.Empty(_publisher.Deleted);
    }

    [Fact]
    public async Task DeleteAsync_DeletedTwice_SecondTimeThrowsEventNotFound()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Triangle(), CancellationToken.None);
        await _service.DeleteAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<EventNotFoundException>(() => _service.DeleteAsync(created.Id, CancellationToken.None));

        Assert.Single(_publisher.Deleted);
    }

    // --- Deleting a zone (ID-36) ---

    [Fact]
    public async Task DeleteZoneAsync_ExistingZone_RemovesItSavesAndPublishesUpdatedWithoutIt()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Zone removed = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        Zone kept = await _service.AddZoneAsync(created.Id, "Hele pladsen", Square(), null, CancellationToken.None);
        int updatesBefore = _repository.UpdateCount;
        _publisher.Updated.Clear();

        await _service.DeleteZoneAsync(created.Id, removed.Id, CancellationToken.None);

        Event stored = await _service.GetEventAsync(created.Id, CancellationToken.None);
        Assert.Equal(kept.Id, Assert.Single(stored.Zones).Id);
        Assert.Equal(updatesBefore + 1, _repository.UpdateCount);
        Event published = Assert.Single(_publisher.Updated);
        Assert.Equal(kept.Id, Assert.Single(published.Zones).Id);
        Assert.Empty(_publisher.Deleted);
    }

    // Like events (ID-35), zones of an ended event can be deleted too
    [Fact]
    public async Task DeleteZoneAsync_ZoneOfAnEndedEvent_IsDeleted()
    {
        Event ended = new Event("Roskilde 2025", DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-9), 10, new Boundary(Square()));
        await _repository.SaveAsync(ended, CancellationToken.None);
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", new Boundary(Triangle()));
        ended.AddZone(zone);

        await _service.DeleteZoneAsync(ended.Id, zone.Id, CancellationToken.None);

        Assert.Empty(ended.Zones);
        Assert.Single(_publisher.Updated);
    }

    [Fact]
    public async Task DeleteZoneAsync_UnknownEvent_ThrowsEventNotFoundAndPublishesNothing()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.DeleteZoneAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));

        Assert.Equal(0, _repository.UpdateCount);
        Assert.Empty(_publisher.Updated);
    }

    [Fact]
    public async Task DeleteZoneAsync_UnknownZone_ThrowsZoneNotFoundAndChangesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        int updatesBefore = _repository.UpdateCount;
        _publisher.Updated.Clear();
        Guid unknownZoneId = Guid.NewGuid();

        ZoneNotFoundException exception = await Assert.ThrowsAsync<ZoneNotFoundException>(
            () => _service.DeleteZoneAsync(created.Id, unknownZoneId, CancellationToken.None));

        Assert.Equal(created.Id, exception.EventId);
        Assert.Equal(unknownZoneId, exception.ZoneId);
        Assert.Single(created.Zones);
        Assert.Equal(updatesBefore, _repository.UpdateCount);
        Assert.Empty(_publisher.Updated);
    }

    [Fact]
    public async Task DeleteZoneAsync_ZoneOfAnotherEvent_ThrowsZoneNotFound()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event first = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Event second = await _service.CreateAsync("Smukfest", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Zone zoneOfSecond = await _service.AddZoneAsync(second.Id, "Orange Scene", Triangle(), null, CancellationToken.None);

        await Assert.ThrowsAsync<ZoneNotFoundException>(
            () => _service.DeleteZoneAsync(first.Id, zoneOfSecond.Id, CancellationToken.None));

        Assert.Single(second.Zones);
    }

    // --- EditZoneAsync (ID-34) ---

    [Fact]
    public async Task EditZoneAsync_ExistingZone_SavesPublishesAndTellsTheLiveOverview()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        int updatesBefore = _repository.UpdateCount;
        _publisher.Updated.Clear();
        _liveMonitor.Changed.Clear();

        Zone edited = await _service.EditZoneAsync(created.Id, zone.Id, "Arena", Square(), 500, CancellationToken.None);

        Assert.Equal(zone.Id, edited.Id);
        Assert.Equal("Arena", edited.Name);
        Assert.Equal(500, edited.Capacity);
        Event stored = await _service.GetEventAsync(created.Id, CancellationToken.None);
        Assert.Equal("Arena", Assert.Single(stored.Zones).Name);
        Assert.Equal(updatesBefore + 1, _repository.UpdateCount);
        Assert.Equal("Arena", Assert.Single(Assert.Single(_publisher.Updated).Zones).Name);
        Assert.Equal("Arena", Assert.Single(Assert.Single(_liveMonitor.Changed).Zones).Name);
    }

    // Like deleting (ID-36), zones of an ended event can be edited too
    [Fact]
    public async Task EditZoneAsync_ZoneOfAnEndedEvent_IsEdited()
    {
        Event ended = new Event("Roskilde 2025", DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-9), 10, new Boundary(Square()));
        await _repository.SaveAsync(ended, CancellationToken.None);
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", new Boundary(Triangle()));
        ended.AddZone(zone);

        await _service.EditZoneAsync(ended.Id, zone.Id, "Arena", Triangle(), null, CancellationToken.None);

        Assert.Equal("Arena", Assert.Single(ended.Zones).Name);
    }

    [Fact]
    public async Task EditZoneAsync_UnknownEvent_ThrowsEventNotFoundAndPublishesNothing()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _service.EditZoneAsync(Guid.NewGuid(), Guid.NewGuid(), "Arena", Triangle(), null, CancellationToken.None));

        Assert.Equal(0, _repository.UpdateCount);
        Assert.Empty(_publisher.Updated);
    }

    // 404 before the values are checked: an unknown zone with too few points is still "not found"
    [Fact]
    public async Task EditZoneAsync_UnknownZoneWithInvalidArea_ThrowsZoneNotFound()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Guid unknownZoneId = Guid.NewGuid();

        ZoneNotFoundException exception = await Assert.ThrowsAsync<ZoneNotFoundException>(
            () => _service.EditZoneAsync(created.Id, unknownZoneId, "Arena", Triangle().Take(2), null, CancellationToken.None));

        Assert.Equal(unknownZoneId, exception.ZoneId);
        Assert.Empty(_publisher.Updated);
    }

    [Fact]
    public async Task EditZoneAsync_NameTaken_ThrowsAndSavesNothing()
    {
        DateTime start = DateTime.UtcNow.AddDays(1);
        Event created = await _service.CreateAsync("Roskilde", start, start.AddHours(12), 10, Square(), CancellationToken.None);
        Zone zone = await _service.AddZoneAsync(created.Id, "Orange Scene", Triangle(), null, CancellationToken.None);
        await _service.AddZoneAsync(created.Id, "Arena", Triangle(), null, CancellationToken.None);
        int updatesBefore = _repository.UpdateCount;
        _publisher.Updated.Clear();
        _liveMonitor.Changed.Clear();

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.EditZoneAsync(created.Id, zone.Id, "ARENA", Triangle(), null, CancellationToken.None));

        Assert.Equal("name", exception.ParamName);
        Assert.Equal(updatesBefore, _repository.UpdateCount);
        Assert.Empty(_publisher.Updated);
        Assert.Empty(_liveMonitor.Changed);
    }

    private static List<GeoPoint> BowTie(List<GeoPoint> square)
    {
        return [square[0], square[1], square[3], square[2]];
    }

    // Contains Triangle()
    private static List<GeoPoint> Square()
    {
        return new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.859, Longitude = 9.849 },
            new GeoPoint { Latitude = 55.866, Longitude = 9.849 },
            new GeoPoint { Latitude = 55.866, Longitude = 9.859 },
            new GeoPoint { Latitude = 55.859, Longitude = 9.859 }
        };
    }

    private static List<GeoPoint> Triangle()
    {
        return new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.860, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.858 }
        };
    }
}
