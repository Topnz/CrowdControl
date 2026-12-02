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
