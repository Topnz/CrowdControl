using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// FakeEventsApi answers like the Api, so pages can be built with ?feed=fake: the same
/// exceptions, keys and order of checks. "Inside the event" is only checked against the
/// event's bounding box.
/// </summary>
public class FakeEventsApiTests
{
    private readonly FakeEventsApi _api = new FakeEventsApi();

    [Fact]
    public async Task GetEventAsync_DemoEvent_IsTheFakeSmukfestWithItsStagesAsZones()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        Assert.Equal(FakeSmukfest.Name, demo.Name);
        Assert.Equal(4, demo.Area.Count);
        Assert.Equal(FakeSmukfest.Stages.Select(stage => stage.Name), demo.Zones.Select(zone => zone.Name));
        Assert.True(demo.EndTime > DateTime.UtcNow);
    }

    // ?feed=fake shows something in both of the sidebar's lists, with a running event that ends soon
    [Fact]
    public async Task GetEventsAsync_HasRunningUpcomingAndEndedEventsIncludingTheDemoEvent()
    {
        DateTime now = DateTime.UtcNow;

        IReadOnlyList<EventDto> events = await _api.GetEventsAsync();

        Assert.Contains(events, e => e.EventId == FakeEventsApi.DemoEventId);
        Assert.Contains(events, e => e.StartTime <= now && now < e.EndTime);
        Assert.Contains(events, e => e.StartTime > now);
        Assert.Contains(events, e => e.EndTime <= now);
        Assert.Contains(events, e => e.StartTime <= now && e.EndTime > now && e.EndTime <= now.AddMinutes(5));
    }

    [Fact]
    public async Task CreateEventAsync_ValidEvent_CanBeFetchedAfterwards()
    {
        EventDto created = await _api.CreateEventAsync(CreateRequest("Nyt event", DateTimeOffset.UtcNow.AddHours(1)));

        Assert.NotEqual(Guid.Empty, created.EventId);
        Assert.Empty(created.Zones);
        EventDto fetched = await _api.GetEventAsync(created.EventId);
        Assert.Equal("Nyt event", fetched.Name);
    }

    [Fact]
    public async Task CreateEventAsync_EndInThePast_ThrowsValidationForEndTime()
    {
        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateEventAsync(CreateRequest("Gammelt event", DateTimeOffset.UtcNow.AddHours(-5))));

        Assert.Equal(["End time must be in the future"], exception.For("endTime"));
    }

    [Fact]
    public async Task CreateEventAsync_SameNameAndStartTime_ThrowsValidationForName()
    {
        DateTimeOffset start = DateTimeOffset.UtcNow.AddHours(1);
        await _api.CreateEventAsync(CreateRequest("Dublet", start));

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateEventAsync(CreateRequest("Dublet", start)));

        Assert.NotEmpty(exception.For("name"));
    }

    private static CreateEventRequestDto CreateRequest(string name, DateTimeOffset start)
    {
        return new CreateEventRequestDto
        {
            Name = name,
            StartTime = start,
            EndTime = start.AddHours(3),
            SendIntervalSeconds = 10,
            Area = InsideTheDemoEvent()
        };
    }

    [Fact]
    public async Task GetEventAsync_UnknownId_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(() => _api.GetEventAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateZoneAsync_ZoneInsideTheEvent_IsReturnedAndPartOfTheEvent()
    {
        ZoneDto zone = await _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Bar", InsideTheDemoEvent()));

        Assert.NotEqual(Guid.Empty, zone.ZoneId);
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        Assert.Contains(demo.Zones, existing => existing.ZoneId == zone.ZoneId && existing.Name == "Bar");
    }

    [Fact]
    public async Task CreateZoneAsync_WithCapacity_KeepsTheCapacity()
    {
        CreateZoneRequestDto request = Request("Bar", InsideTheDemoEvent());
        request.Capacity = 300;

        ZoneDto zone = await _api.CreateZoneAsync(FakeEventsApi.DemoEventId, request);

        Assert.Equal(300, zone.Capacity);
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        Assert.Equal(300, demo.Zones.Single(existing => existing.ZoneId == zone.ZoneId).Capacity);
    }

    [Fact]
    public async Task CreateZoneAsync_CapacityZero_ThrowsWithCapacity()
    {
        CreateZoneRequestDto request = Request("Bar", InsideTheDemoEvent());
        request.Capacity = 0;

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, request));

        Assert.Contains("capacity", exception.Errors.Keys);
    }

    [Fact]
    public async Task CreateZoneAsync_NameTakenIgnoringCase_ThrowsWithName()
    {
        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("BØGESCENERNE", InsideTheDemoEvent())));

        Assert.Single(exception.For("name"));
        Assert.Empty(exception.For("area"));
    }

    [Fact]
    public async Task CreateZoneAsync_EmptyNameAndTwoPoints_ThrowsWithBothFields()
    {
        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request(" ", InsideTheDemoEvent().Take(2).ToList())));

        Assert.Single(exception.For("name"));
        Assert.Single(exception.For("area"));
    }

    [Fact]
    public async Task CreateZoneAsync_PointOutsideTheEvent_ThrowsWithArea()
    {
        List<GeoPointDto> area = InsideTheDemoEvent();
        area[1] = new GeoPointDto { Latitude = 56.05, Longitude = 9.94 };

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Parkering", area)));

        Assert.Equal(["The zone must lie inside the event's area"], exception.For("area"));
    }

    // --- EditZoneAsync (ID-34): the same rules as the Api ---

    [Fact]
    public async Task EditZoneAsync_NewNameAndCapacity_ReplacesTheZoneKeepingItsId()
    {
        ZoneDto zone = await _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Bar", InsideTheDemoEvent()));

        ZoneDto edited = await _api.EditZoneAsync(FakeEventsApi.DemoEventId, zone.ZoneId,
            new EditZoneRequestDto { Name = "Cocktailbar", Area = InsideTheDemoEvent(), Capacity = 80 });

        Assert.Equal(zone.ZoneId, edited.ZoneId);
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        ZoneDto stored = demo.Zones.Single(existing => existing.ZoneId == zone.ZoneId);
        Assert.Equal("Cocktailbar", stored.Name);
        Assert.Equal(80, stored.Capacity);
    }

    [Fact]
    public async Task EditZoneAsync_OwnNameInOtherCase_IsAllowed()
    {
        ZoneDto zone = await _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Bar", InsideTheDemoEvent()));

        ZoneDto edited = await _api.EditZoneAsync(FakeEventsApi.DemoEventId, zone.ZoneId,
            new EditZoneRequestDto { Name = "BAR", Area = InsideTheDemoEvent() });

        Assert.Equal("BAR", edited.Name);
    }

    [Fact]
    public async Task EditZoneAsync_NameOfAnotherZone_ThrowsWithName()
    {
        ZoneDto zone = await _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Bar", InsideTheDemoEvent()));

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.EditZoneAsync(FakeEventsApi.DemoEventId, zone.ZoneId,
                new EditZoneRequestDto { Name = "BØGESCENERNE", Area = InsideTheDemoEvent() }));

        Assert.Single(exception.For("name"));
    }

    [Fact]
    public async Task EditZoneAsync_UnknownZone_ThrowsZoneNotFound()
    {
        await Assert.ThrowsAsync<ZoneNotFoundException>(
            () => _api.EditZoneAsync(FakeEventsApi.DemoEventId, Guid.NewGuid(),
                new EditZoneRequestDto { Name = "Bar", Area = InsideTheDemoEvent() }));
    }

    // A page that changes a returned DTO must not change the fake's data
    [Fact]
    public async Task GetEventAsync_ReturnsACopy()
    {
        EventDto first = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        first.Zones.Clear();

        EventDto second = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        Assert.Equal(FakeSmukfest.Stages.Count, second.Zones.Count);
    }

    [Fact]
    public async Task CreateZoneAsync_UnknownEvent_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _api.CreateZoneAsync(Guid.NewGuid(), Request("Bar", InsideTheDemoEvent())));
    }

    [Fact]
    public async Task EditEventAsync_ValidChange_IsStoredAndKeepsTheZones()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        EventDto edited = await _api.EditEventAsync(FakeEventsApi.DemoEventId, EditRequest(demo, "Nyt navn", demo.Area));

        Assert.Equal("Nyt navn", edited.Name);
        EventDto stored = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        Assert.Equal("Nyt navn", stored.Name);
        // The demo event is the fake Smukfest; editing keeps all its stages
        Assert.Equal(demo.Zones.Select(zone => zone.Name), stored.Zones.Select(zone => zone.Name));
    }

    [Fact]
    public async Task EditEventAsync_EndBeforeStart_ThrowsValidationForEndTime()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        EditEventRequestDto request = EditRequest(demo, demo.Name, demo.Area);
        request.EndTime = request.StartTime.AddHours(-1);

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.EditEventAsync(FakeEventsApi.DemoEventId, request));

        Assert.NotEmpty(exception.For("endTime"));
    }

    [Fact]
    public async Task EditEventAsync_EndInThePast_ThrowsValidationForEndTime()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        EditEventRequestDto request = EditRequest(demo, demo.Name, demo.Area);
        request.StartTime = DateTimeOffset.UtcNow.AddHours(-3);
        request.EndTime = DateTimeOffset.UtcNow.AddHours(-1);

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.EditEventAsync(FakeEventsApi.DemoEventId, request));

        Assert.Equal(["End time must be in the future"], exception.For("endTime"));
    }

    [Fact]
    public async Task EditEventAsync_AreaThatLeavesTheZoneOutside_ThrowsValidationForArea()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.EditEventAsync(FakeEventsApi.DemoEventId, EditRequest(demo, demo.Name, InsideTheDemoEvent())));

        Assert.NotEmpty(exception.For("area"));
    }

    [Fact]
    public async Task EditEventAsync_UnknownId_ThrowsEventNotFound()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _api.EditEventAsync(Guid.NewGuid(), EditRequest(demo, demo.Name, demo.Area)));
    }

    [Fact]
    public async Task DeleteEventAsync_EndedEvent_IsGoneAfterwards()
    {
        await _api.DeleteEventAsync(FakeEventsApi.PastSmukfestId);

        await Assert.ThrowsAsync<EventNotFoundException>(() => _api.GetEventAsync(FakeEventsApi.PastSmukfestId));
        Assert.DoesNotContain(await _api.GetEventsAsync(), e => e.EventId == FakeEventsApi.PastSmukfestId);
    }

    [Fact]
    public async Task DeleteEventAsync_UnknownId_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(() => _api.DeleteEventAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteZoneAsync_RemovesOnlyThatZone()
    {
        EventDto before = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        ZoneDto deleted = before.Zones[0];

        await _api.DeleteZoneAsync(FakeEventsApi.DemoEventId, deleted.ZoneId);

        EventDto after = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        Assert.Equal(before.Zones.Count - 1, after.Zones.Count);
        Assert.DoesNotContain(after.Zones, zone => zone.ZoneId == deleted.ZoneId);
    }

    [Fact]
    public async Task DeleteZoneAsync_ZoneAlreadyDeleted_ThrowsZoneNotFound()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        Guid zoneId = demo.Zones[0].ZoneId;
        await _api.DeleteZoneAsync(FakeEventsApi.DemoEventId, zoneId);

        await Assert.ThrowsAsync<ZoneNotFoundException>(() => _api.DeleteZoneAsync(FakeEventsApi.DemoEventId, zoneId));
    }

    [Fact]
    public async Task DeleteZoneAsync_ZoneOfAnotherEvent_ThrowsZoneNotFound()
    {
        // Like Event.RemoveZone: a zone is only looked for in its own event
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        EventDto other = (await _api.GetEventsAsync()).First(e => e.EventId != FakeEventsApi.DemoEventId && e.Zones.Count == 0);

        await Assert.ThrowsAsync<ZoneNotFoundException>(() => _api.DeleteZoneAsync(other.EventId, demo.Zones[0].ZoneId));
    }

    [Fact]
    public async Task DeleteZoneAsync_UnknownEvent_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(() => _api.DeleteZoneAsync(Guid.NewGuid(), Guid.NewGuid()));
    }

    private static EditEventRequestDto EditRequest(EventDto source, string name, List<GeoPointDto> area)
    {
        return new EditEventRequestDto
        {
            Name = name,
            StartTime = source.StartTime,
            EndTime = source.EndTime,
            SendIntervalSeconds = source.SendIntervalSeconds,
            Area = area
        };
    }

    private static CreateZoneRequestDto Request(string name, List<GeoPointDto> area)
    {
        return new CreateZoneRequestDto { Name = name, Area = area };
    }

    // The demo event (the fake Smukfest) covers latitude 56.0285–56.0345 and longitude 9.9330–9.9480
    private static List<GeoPointDto> InsideTheDemoEvent()
    {
        return
        [
            new GeoPointDto { Latitude = 56.0290, Longitude = 9.9460 },
            new GeoPointDto { Latitude = 56.0300, Longitude = 9.9460 },
            new GeoPointDto { Latitude = 56.0300, Longitude = 9.9475 }
        ];
    }
}
