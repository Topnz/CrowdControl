using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The "sim" data mode: positions made up for the event the page shows, with its real area and
/// zones. The fake events stand in for the Api.
/// </summary>
public class SimulatedHeatmapFeedTests
{
    private static SimulatedHeatmapFeed Feed(FakeEventsApi events) =>
        new SimulatedHeatmapFeed(events, TimeSpan.FromSeconds(3), new Random(42));

    [Fact]
    public async Task SendsNothingUntilAnEventIsFollowed()
    {
        SimulatedHeatmapFeed feed = Feed(new FakeEventsApi());

        Assert.Null(await feed.NextSnapshotAsync());
    }

    [Fact]
    public async Task SendsNothingForAnEventThatDoesNotExist()
    {
        SimulatedHeatmapFeed feed = Feed(new FakeEventsApi());
        feed.Follow(Guid.NewGuid());

        Assert.Null(await feed.NextSnapshotAsync());
    }

    [Fact]
    public async Task SnapshotsAreForTheFollowedEventAndMatchContract()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);
        feed.Follow(demo.EventId);

        for (int i = 0; i < 5; i++)
        {
            HeatmapSnapshotDto? snapshot = await feed.NextSnapshotAsync();

            Assert.NotNull(snapshot);
            HeatmapSnapshotContractTests.AssertMatchesContract(snapshot);
            Assert.Equal(demo.Name, snapshot.EventName);
            Assert.Equal(demo.Zones.Select(zone => zone.Name).Order(), snapshot.Zones.Select(zone => zone.Name).Order());
            Assert.All(snapshot.Zones, zone => Assert.True(zone.Count > 0));
        }
    }

    // Participants, not positions: the crowd does not grow from one snapshot to the next
    [Fact]
    public async Task TheCrowdStaysTheSameSize()
    {
        FakeEventsApi events = new FakeEventsApi();
        SimulatedHeatmapFeed feed = Feed(events);
        feed.Follow(FakeEventsApi.DemoEventId);

        int first = (await feed.NextSnapshotAsync())!.Cells.Sum(cell => cell.Count);
        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(first, (await feed.NextSnapshotAsync())!.Cells.Sum(cell => cell.Count));
        }
    }

    // Every cell lies in the grid of the event's area, so the map draws it inside the area
    [Fact]
    public async Task CellsLieInsideTheEventsArea()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);
        feed.Follow(demo.EventId);

        HeatmapSnapshotDto snapshot = (await feed.NextSnapshotAsync())!;

        double north = demo.Area.Max(point => point.Latitude);
        double east = demo.Area.Max(point => point.Longitude);
        Assert.All(snapshot.Cells, cell =>
        {
            Assert.InRange(cell.X, 0, (int)((east - snapshot.MinLon) / snapshot.CellSizeLon));
            Assert.InRange(cell.Y, 0, (int)((north - snapshot.MinLat) / snapshot.CellSizeLat));
        });
    }

    [Fact]
    public async Task AZoneCreatedLaterGetsACrowd()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);
        feed.Follow(demo.EventId);
        int before = (await feed.NextSnapshotAsync())!.Cells.Sum(cell => cell.Count);

        // A small square inside the first zone, so it is inside the event's area too
        List<GeoPointDto> first = demo.Zones[0].Area;
        double latitude = first.Average(point => point.Latitude);
        double longitude = first.Average(point => point.Longitude);
        const double half = 0.0002;
        await events.CreateZoneAsync(demo.EventId, new CreateZoneRequestDto
        {
            Name = "Simulated new zone",
            Area =
            [
                new GeoPointDto { Latitude = latitude - half, Longitude = longitude - half },
                new GeoPointDto { Latitude = latitude - half, Longitude = longitude + half },
                new GeoPointDto { Latitude = latitude + half, Longitude = longitude + half },
                new GeoPointDto { Latitude = latitude + half, Longitude = longitude - half }
            ]
        });

        HeatmapSnapshotDto after = (await feed.NextSnapshotAsync())!;

        Assert.True(after.Cells.Sum(cell => cell.Count) > before);
        Assert.True(after.Zones.Single(zone => zone.Name == "Simulated new zone").Count > 0);
    }

    // Signing out stops the feed (ID-32); signing in again starts the same feed again
    [Fact]
    public async Task StopAsync_StopsSnapshots_AndStartAsyncStartsThemAgain()
    {
        await using SimulatedHeatmapFeed feed = new SimulatedHeatmapFeed(new FakeEventsApi(), TimeSpan.FromMilliseconds(10), new Random(42));
        feed.Follow(FakeEventsApi.DemoEventId);
        int received = 0;
        TaskCompletionSource firstReceived = new TaskCompletionSource();
        TaskCompletionSource againReceived = new TaskCompletionSource();
        bool stopped = false;
        feed.SnapshotReceived += _ =>
        {
            Interlocked.Increment(ref received);
            (Volatile.Read(ref stopped) ? againReceived : firstReceived).TrySetResult();
            return Task.CompletedTask;
        };

        await feed.StartAsync();
        await firstReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await feed.StopAsync();
        int afterStop = received;
        await Task.Delay(50);
        Assert.Equal(afterStop, received);

        Volatile.Write(ref stopped, true);
        await feed.StartAsync();
        await againReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(received > afterStop);
    }
}
