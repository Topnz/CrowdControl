using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The "sim" data mode: participants made up in every running event, with its real area and
/// zones. The fake events stand in for the Api: the demo Smukfest and "Friday Bar Week 44" are
/// running, the others upcoming or ended.
/// </summary>
public class SimulatedHeatmapFeedTests
{
    private static SimulatedHeatmapFeed Feed(FakeEventsApi events) =>
        new SimulatedHeatmapFeed(events, TimeSpan.FromSeconds(3), new Random(42));

    private static async Task<HeatmapSnapshotDto> NextFor(SimulatedHeatmapFeed feed, string eventName) =>
        (await feed.NextSnapshotsAsync()).Single(snapshot => snapshot.EventName == eventName);

    // Like the Api (ID-26): one snapshot per running event, none for upcoming or ended ones
    [Fact]
    public async Task SendsOneSnapshotPerRunningEvent()
    {
        FakeEventsApi events = new FakeEventsApi();
        DateTime now = DateTime.UtcNow;
        List<string> running = (await events.GetEventsAsync())
            .Where(e => e.StartTime <= now && now < e.EndTime)
            .Select(e => e.Name).Order().ToList();
        SimulatedHeatmapFeed feed = Feed(events);

        IReadOnlyList<HeatmapSnapshotDto> snapshots = await feed.NextSnapshotsAsync();

        Assert.Equal(2, running.Count);
        Assert.Equal(running, snapshots.Select(snapshot => snapshot.EventName).Order());
    }

    // The page's event comes first, so it does not wait for the others
    [Fact]
    public async Task TheFollowedEventComesFirst()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto other = (await events.GetEventsAsync()).Single(e => e.Name == "Friday Bar Week 44");
        SimulatedHeatmapFeed feed = Feed(events);
        feed.Follow(other.EventId);

        Assert.Equal(other.Name, (await feed.NextSnapshotsAsync())[0].EventName);
    }

    [Fact]
    public async Task SnapshotsMatchContract_WithEveryZoneOfTheEvent()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);

        for (int i = 0; i < 5; i++)
        {
            HeatmapSnapshotDto snapshot = await NextFor(feed, demo.Name);

            HeatmapSnapshotContractTests.AssertMatchesContract(snapshot);
            Assert.Equal(demo.Zones.Select(zone => zone.Name), snapshot.Zones.Select(zone => zone.Name));
            Assert.All(snapshot.Zones, zone => Assert.True(zone.Count > 0));
        }
    }

    // Participants, not positions: the crowd does not grow from one snapshot to the next, also
    // while the zones' counts swing (walkers step into and out of the zones)
    [Fact]
    public async Task TheCrowdStaysTheSameSize()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);

        int first = (await NextFor(feed, demo.Name)).Cells.Sum(cell => cell.Count);
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(first, (await NextFor(feed, demo.Name)).Cells.Sum(cell => cell.Count));
        }
    }

    // Every zone with a capacity stays near its profile (within its swing and a little noise)
    [Fact]
    public async Task ZonesWithACapacityStayNearTheirProfile()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);

        for (int i = 0; i < 40; i++)
        {
            HeatmapSnapshotDto snapshot = await NextFor(feed, demo.Name);
            foreach (ZoneDto zone in demo.Zones.Where(zone => zone.Capacity != null))
            {
                (double level, double swing) = SimulatedHeatmapFeed.ProfileFor(zone.ZoneId);
                int count = snapshot.Zones.Single(candidate => candidate.Name == zone.Name).Count;
                Assert.True(count / (double)zone.Capacity!.Value >= level - swing - 0.05 && count / (double)zone.Capacity!.Value <= level + swing + 0.05, $"tick {i} {zone.Name} {count}/{zone.Capacity} level {level} swing {swing}");
            }
        }
    }

    // There are profiles below the 90 % warning, around it, around full and over capacity
    [Fact]
    public void ProfilesCoverEveryCapacityLevel()
    {
        Random random = new Random(1);
        List<double> levels = Enumerable.Range(0, 500)
            .Select(_ =>
            {
                byte[] bytes = new byte[16];
                random.NextBytes(bytes);
                return SimulatedHeatmapFeed.ProfileFor(new Guid(bytes)).Level;
            })
            .ToList();

        Assert.Contains(levels, level => level < 0.85);
        Assert.Contains(levels, level => level == 0.90);
        Assert.Contains(levels, level => level == 1.00);
        Assert.Contains(levels, level => level == 1.10);
    }

    // Every cell lies in the grid of the event's area, so the map draws it inside the area
    [Fact]
    public async Task CellsLieInsideTheEventsArea()
    {
        FakeEventsApi events = new FakeEventsApi();
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        SimulatedHeatmapFeed feed = Feed(events);

        HeatmapSnapshotDto snapshot = await NextFor(feed, demo.Name);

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
        int before = (await NextFor(feed, demo.Name)).Cells.Sum(cell => cell.Count);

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

        HeatmapSnapshotDto after = await NextFor(feed, demo.Name);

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
