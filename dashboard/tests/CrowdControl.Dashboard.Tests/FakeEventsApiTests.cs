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
    public async Task GetEventAsync_DemoEvent_HasAnAreaAndOneZone()
    {
        EventDto demo = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        Assert.Equal(4, demo.Area.Count);
        Assert.Equal("Scene", Assert.Single(demo.Zones).Name);
        Assert.True(demo.EndTime > DateTime.UtcNow);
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
    public async Task CreateZoneAsync_NameTakenIgnoringCase_ThrowsWithName()
    {
        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("SCENE", InsideTheDemoEvent())));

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
        area[1] = new GeoPointDto { Latitude = 55.70, Longitude = 12.567 };

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => _api.CreateZoneAsync(FakeEventsApi.DemoEventId, Request("Parkering", area)));

        Assert.Equal(["The zone must lie inside the event's area"], exception.For("area"));
    }

    // A page that changes a returned DTO must not change the fake's data
    [Fact]
    public async Task GetEventAsync_ReturnsACopy()
    {
        EventDto first = await _api.GetEventAsync(FakeEventsApi.DemoEventId);
        first.Zones.Clear();

        EventDto second = await _api.GetEventAsync(FakeEventsApi.DemoEventId);

        Assert.Single(second.Zones);
    }

    [Fact]
    public async Task CreateZoneAsync_UnknownEvent_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _api.CreateZoneAsync(Guid.NewGuid(), Request("Bar", InsideTheDemoEvent())));
    }

    private static CreateZoneRequestDto Request(string name, List<GeoPointDto> area)
    {
        return new CreateZoneRequestDto { Name = name, Area = area };
    }

    // The demo event covers latitude 55.6741–55.6781 and longitude 12.5653–12.5723
    private static List<GeoPointDto> InsideTheDemoEvent()
    {
        return
        [
            new GeoPointDto { Latitude = 55.6765, Longitude = 12.5700 },
            new GeoPointDto { Latitude = 55.6775, Longitude = 12.5700 },
            new GeoPointDto { Latitude = 55.6775, Longitude = 12.5715 }
        ];
    }
}
