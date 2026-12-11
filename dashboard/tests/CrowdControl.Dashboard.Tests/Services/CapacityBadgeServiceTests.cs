using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;
using CrowdControl.Dashboard.Services;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// The sidebar's capacity circles (ID-27) come from the live feed while someone is signed in;
/// signing out (ID-32) stops the feed and forgets the counts.
/// </summary>
public class CapacityBadgeServiceTests
{
    private readonly ManualHeatmapFeed _feed = new ManualHeatmapFeed();
    private readonly SessionStore _sessions = new SessionStore(new FakeSessionStorage());

    [Fact]
    public async Task StartAsync_TwiceStartsTheFeedOnce()
    {
        using CapacityBadgeService service = new CapacityBadgeService(_feed, _sessions);

        await service.StartAsync();
        await service.StartAsync();

        Assert.Equal(1, _feed.Starts);
    }

    [Fact]
    public async Task Snapshot_WithAZoneAtNinetyPercent_ShowsItForTheEventAndRaisesChanged()
    {
        using CapacityBadgeService service = new CapacityBadgeService(_feed, _sessions);
        int changes = 0;
        service.Changed += () => changes++;
        await service.StartAsync();

        await _feed.SendAsync(Snapshot("Smukfest", count: 450, capacity: 500));

        Assert.Equal(new ZoneWarnings(NearlyFull: 1, OverCapacity: 0), service.For(Event("Smukfest")));
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task SignOut_StopsTheFeedAndForgetsTheCounts()
    {
        using CapacityBadgeService service = new CapacityBadgeService(_feed, _sessions);
        await service.StartAsync();
        await _feed.SendAsync(Snapshot("Smukfest", count: 600, capacity: 500));

        await _sessions.ClearAsync();

        Assert.Equal(1, _feed.Stops);
        Assert.False(_feed.HasListeners);
        Assert.Equal(default, service.For(Event("Smukfest")));
    }

    [Fact]
    public async Task SignInAgain_StartsTheFeedAgain()
    {
        using CapacityBadgeService service = new CapacityBadgeService(_feed, _sessions);
        await service.StartAsync();
        await _sessions.ClearAsync();

        await service.StartAsync();

        Assert.Equal(2, _feed.Starts);
        Assert.True(_feed.HasListeners);
    }

    private static HeatmapSnapshotDto Snapshot(string eventName, int count, int capacity) => new HeatmapSnapshotDto
    {
        EventName = eventName,
        Timestamp = DateTime.UtcNow,
        Zones = [new ZoneCountDto { Name = "Main Stage", Count = count, Capacity = capacity }]
    };

    private static EventDto Event(string name) =>
        TestEvents.Event(name, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1));
}
