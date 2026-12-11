using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The fake must send what the real Api sends, otherwise offline mode shows data that never
/// occurs in production.
/// </summary>
public class FakeHeatmapFeedTests
{
    [Fact]
    public void SnapshotsMatchContract()
    {
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(42));

        for (int i = 0; i < 20; i++)
        {
            HeatmapSnapshotContractTests.AssertMatchesContract(feed.NextSnapshot());
        }
    }

    [Fact]
    public void ZonesCoverNoCapacityNearCapacityAndOverCapacity()
    {
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(42));

        HeatmapSnapshotDto snapshot = feed.NextSnapshot();

        Assert.Contains(snapshot.Zones, zone => zone.Capacity == null);
        Assert.Contains(snapshot.Zones, zone => zone.Count >= 0.9 * zone.Capacity && zone.Count <= zone.Capacity);
        Assert.Contains(snapshot.Zones, zone => zone.Count > zone.Capacity);
        Assert.NotEmpty(snapshot.Cells);
    }

    // The map and the zone list must agree: a zone's cells add up to the zone's count
    [Fact]
    public void CellsInsideAZoneAddUpToTheZonesCount()
    {
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(7));

        HeatmapSnapshotDto snapshot = feed.NextSnapshot();

        foreach (FakeSmukfest.Stage stage in FakeSmukfest.Stages)
        {
            int inCells = snapshot.Cells
                .Where(cell => stage.Contains(
                    snapshot.MinLat + (cell.Y + 0.5) * snapshot.CellSizeLat,
                    snapshot.MinLon + (cell.X + 0.5) * snapshot.CellSizeLon))
                .Sum(cell => cell.Count);
            Assert.Equal(snapshot.Zones.Single(zone => zone.Name == stage.Name).Count, inCells);
        }
    }

    // The zones' names are the demo event's, so the Active Event page finds their counts
    [Fact]
    public async Task ZoneNamesMatchTheFakeEventsZones()
    {
        HeatmapSnapshotDto snapshot = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(1)).NextSnapshot();
        EventDto demo = await new FakeEventsApi().GetEventAsync(FakeEventsApi.DemoEventId);

        Assert.Equal(demo.Zones.Select(zone => zone.Name), snapshot.Zones.Select(zone => zone.Name));
        Assert.Equal(demo.Area.Min(point => point.Latitude), snapshot.MinLat);
        Assert.Equal(demo.Area.Min(point => point.Longitude), snapshot.MinLon);
    }

    // ID-26: a zone created with the fake gets a count in the next snapshot, like with the Api
    [Fact]
    public async Task NextSnapshotAsync_ZoneCreatedWithTheFake_CountsThePeopleInsideIt()
    {
        FakeEventsApi events = new FakeEventsApi();
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(3), events);
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        await events.CreateZoneAsync(FakeEventsApi.DemoEventId,
            new CreateZoneRequestDto { Name = "Whole site", Area = demo.Area });

        HeatmapSnapshotDto? snapshot = await feed.NextSnapshotAsync();

        Assert.NotNull(snapshot);
        HeatmapSnapshotContractTests.AssertMatchesContract(snapshot);
        ZoneCountDto wholeSite = snapshot.Zones.Single(zone => zone.Name == "Whole site");
        Assert.Equal(snapshot.Cells.Sum(cell => cell.Count), wholeSite.Count);
        Assert.Null(wholeSite.Capacity);
        Assert.Equal(demo.Zones.Count + 1, snapshot.Zones.Count);
    }

    [Fact]
    public async Task NextSnapshotAsync_StageZoneDeleted_IsLeftOut()
    {
        FakeEventsApi events = new FakeEventsApi();
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(3), events);
        EventDto demo = await events.GetEventAsync(FakeEventsApi.DemoEventId);
        ZoneDto deleted = demo.Zones[0];
        await events.DeleteZoneAsync(FakeEventsApi.DemoEventId, deleted.ZoneId);

        HeatmapSnapshotDto? snapshot = await feed.NextSnapshotAsync();

        Assert.NotNull(snapshot);
        Assert.DoesNotContain(snapshot.Zones, zone => zone.Name == deleted.Name);
        Assert.Equal(demo.Zones.Count - 1, snapshot.Zones.Count);
    }

    [Fact]
    public async Task NextSnapshotAsync_DemoEventDeleted_GivesNoSnapshot()
    {
        FakeEventsApi events = new FakeEventsApi();
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromSeconds(3), new Random(3), events);
        await events.DeleteEventAsync(FakeEventsApi.DemoEventId);

        Assert.Null(await feed.NextSnapshotAsync());
    }

    [Fact]
    public async Task SendsSnapshotsUntilDisposed()
    {
        FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromMilliseconds(10), new Random(42));
        int received = 0;
        TaskCompletionSource threeReceived = new TaskCompletionSource();
        feed.SnapshotReceived += _ =>
        {
            if (Interlocked.Increment(ref received) == 3)
            {
                threeReceived.TrySetResult();
            }
            return Task.CompletedTask;
        };

        await feed.StartAsync();
        await threeReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await feed.DisposeAsync();
        int afterDispose = received;
        await Task.Delay(50);

        Assert.Equal(afterDispose, received);
    }

    // Signing out stops the feed (ID-32); signing in again starts the same feed again
    [Fact]
    public async Task StopAsync_StopsSnapshots_AndStartAsyncStartsThemAgain()
    {
        await using FakeHeatmapFeed feed = new FakeHeatmapFeed(TimeSpan.FromMilliseconds(10), new Random(42));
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

    [Fact]
    public async Task StopAsync_NotStarted_DoesNothing()
    {
        await using FakeHeatmapFeed feed = new FakeHeatmapFeed();

        Exception? error = await Record.ExceptionAsync(async () =>
        {
            await feed.StopAsync();
            await feed.StopAsync();
        });

        Assert.Null(error);
    }
}
