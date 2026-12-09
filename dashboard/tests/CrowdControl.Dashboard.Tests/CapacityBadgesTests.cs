using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The sidebar shows next to each running event how many of its zones are nearly full (amber) and
/// over capacity (red), from the event's latest snapshot, by the zones' colour rule (ID-27).
/// </summary>
public class CapacityBadgesTests
{
    [Fact]
    public void From_CountsEachZoneInOneCircleAtMost()
    {
        HeatmapSnapshotDto snapshot = Snapshot("Smukfest",
            Zone("A", count: 449, capacity: 500),     // 89.8 %: ok
            Zone("B", count: 450, capacity: 500),     // 90 %: nearly full
            Zone("C", count: 500, capacity: 500),     // full, not over: nearly full
            Zone("D", count: 501, capacity: 500),     // over
            Zone("E", count: 9000, capacity: null));  // no capacity: never counted

        ZoneWarnings warnings = ZoneWarnings.From(snapshot);

        Assert.Equal(new ZoneWarnings(NearlyFull: 2, OverCapacity: 1), warnings);
    }

    [Fact]
    public void For_IsZeroBeforeTheEventsFirstSnapshot()
    {
        CapacityBadges badges = new CapacityBadges();

        Assert.Equal(default, badges.For(Event("Smukfest")));
    }

    [Fact]
    public void For_FindsTheEventByNameIgnoringCase()
    {
        CapacityBadges badges = new CapacityBadges();
        badges.Update(Snapshot("SMUKFEST", Zone("A", count: 600, capacity: 500)));

        Assert.Equal(new ZoneWarnings(0, 1), badges.For(Event("Smukfest")));
        Assert.Equal(default, badges.For(Event("Roskilde Festival")));
    }

    [Fact]
    public void Update_IsTrueOnlyWhenTheCountsChange()
    {
        CapacityBadges badges = new CapacityBadges();

        Assert.True(badges.Update(Snapshot("Smukfest", Zone("A", count: 460, capacity: 500))));
        // Another count at the same level: the circles stay the same
        Assert.False(badges.Update(Snapshot("Smukfest", Zone("A", count: 470, capacity: 500))));
        Assert.True(badges.Update(Snapshot("Smukfest", Zone("A", count: 510, capacity: 500))));
        // Back to below 90 %: the circles disappear, which is a change too
        Assert.True(badges.Update(Snapshot("Smukfest", Zone("A", count: 100, capacity: 500))));
        Assert.Equal(default, badges.For(Event("Smukfest")));
    }

    [Fact]
    public void Update_KeepsEachEventsCountsApart()
    {
        CapacityBadges badges = new CapacityBadges();
        badges.Update(Snapshot("Smukfest", Zone("A", count: 460, capacity: 500)));
        badges.Update(Snapshot("Roskilde Festival", Zone("B", count: 600, capacity: 500)));

        Assert.Equal(new ZoneWarnings(1, 0), badges.For(Event("Smukfest")));
        Assert.Equal(new ZoneWarnings(0, 1), badges.For(Event("Roskilde Festival")));
    }

    // Signing out (ID-32) forgets the circles, so the next session does not show old counts
    [Fact]
    public void Clear_ForgetsEveryEventsCounts()
    {
        CapacityBadges badges = new CapacityBadges();
        badges.Update(Snapshot("Smukfest", Zone("A", count: 460, capacity: 500)));
        badges.Update(Snapshot("Roskilde Festival", Zone("B", count: 600, capacity: 500)));

        badges.Clear();

        Assert.Equal(default, badges.For(Event("Smukfest")));
        Assert.Equal(default, badges.For(Event("Roskilde Festival")));
        Assert.True(badges.Update(Snapshot("Smukfest", Zone("A", count: 460, capacity: 500))));
    }

    private static ZoneCountDto Zone(string name, int count, int? capacity) =>
        new ZoneCountDto { Name = name, Count = count, Capacity = capacity };

    private static HeatmapSnapshotDto Snapshot(string eventName, params ZoneCountDto[] zones) =>
        new HeatmapSnapshotDto { EventName = eventName, Timestamp = DateTime.UtcNow, Zones = zones.ToList() };

    private static EventDto Event(string name) => new EventDto
    {
        EventId = Guid.NewGuid(),
        Name = name,
        StartTime = DateTime.UtcNow.AddHours(-1),
        EndTime = DateTime.UtcNow.AddHours(1),
        SendIntervalSeconds = 30,
        Area = [],
        Zones = []
    };
}
