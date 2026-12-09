using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The zones on the Active Event page get their counts from the heatmap snapshot by name, and a
/// colour from how full they are: amber from 90 % of the capacity, red over it (ID-27).
/// </summary>
public class ZoneStatusTests
{
    [Theory]
    [InlineData(100, 89, ZoneLevel.Ok)]
    [InlineData(500, 449, ZoneLevel.Ok)]
    [InlineData(500, 450, ZoneLevel.Warning)]
    [InlineData(500, 500, ZoneLevel.Warning)]
    [InlineData(500, 501, ZoneLevel.Over)]
    [InlineData(500, 0, ZoneLevel.Ok)]
    // Small capacities: 90 % is not a whole number of participants (ID-27)
    [InlineData(1, 0, ZoneLevel.Ok)]
    [InlineData(1, 1, ZoneLevel.Warning)]
    [InlineData(1, 2, ZoneLevel.Over)]
    [InlineData(7, 6, ZoneLevel.Ok)]
    [InlineData(7, 7, ZoneLevel.Warning)]
    [InlineData(7, 8, ZoneLevel.Over)]
    public void Level_FollowsTheShareOfTheCapacity(int capacity, int count, ZoneLevel expected)
    {
        ZoneStatus status = Single(capacity, count);

        Assert.Equal(expected, status.Level);
    }

    // No level without both a count and a capacity, so a zone is never coloured before its first count
    [Theory]
    [InlineData(null, 500)]
    [InlineData(600, null)]
    [InlineData(null, null)]
    [InlineData(600, 0)]
    public void LevelFor_WithoutCountOrCapacity_IsNone(int? count, int? capacity)
    {
        Assert.Equal(ZoneLevel.None, ZoneStatus.LevelFor(count, capacity));
    }

    // "Notify at 90 %" in the event form is the first count that turns the zone amber
    [Theory]
    [InlineData(500, 450)]
    [InlineData(10, 9)]
    [InlineData(7, 7)]
    [InlineData(1, 1)]
    [InlineData(3000, 2700)]
    public void NotifyAt_IsTheFirstCountAtWarning(int capacity, int expected)
    {
        Assert.Equal(expected, ZoneStatus.NotifyAt(capacity));
        Assert.Equal(ZoneLevel.Warning, ZoneStatus.LevelFor(expected, capacity));
        Assert.NotEqual(ZoneLevel.Warning, ZoneStatus.LevelFor(expected - 1, capacity));
    }

    // Before the first snapshot the list already shows the zone's capacity (ID-27)
    [Fact]
    public void WithoutSnapshot_TheCapacityComesFromTheZone()
    {
        EventDto e = Event("Hall A");
        e.Zones[0] = new ZoneDto { ZoneId = e.Zones[0].ZoneId, Name = "Hall A", Area = [], Capacity = 500 };

        ZoneStatus status = Assert.Single(ZoneStatus.For(e, null));

        Assert.Equal(500, status.Capacity);
        Assert.Null(status.Count);
        Assert.Equal(ZoneLevel.None, status.Level);
    }

    [Fact]
    public void Percent_IsRoundedToAWholeNumber()
    {
        Assert.Equal(107, Single(capacity: 60, count: 64).Percent);
        Assert.Equal(90, Single(capacity: 500, count: 452).Percent);
    }

    [Fact]
    public void ZoneWithoutCapacity_HasACountButNoLevelOrPercent()
    {
        ZoneStatus status = Single(capacity: null, count: 38);

        Assert.Equal(38, status.Count);
        Assert.Equal(ZoneLevel.None, status.Level);
        Assert.Null(status.Percent);
    }

    // The snapshot only names its zones (v1); names are unique ignoring case (ID-25)
    [Fact]
    public void For_FindsTheCountByNameIgnoringCase()
    {
        EventDto e = Event("Hall A");
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            Zones = [new ZoneCountDto { Name = "HALL A", Capacity = 500, Count = 452 }]
        };

        ZoneStatus status = Assert.Single(ZoneStatus.For(e, snapshot));

        Assert.Equal(452, status.Count);
        Assert.Equal(500, status.Capacity);
    }

    [Fact]
    public void For_WithoutSnapshotOrMatchingName_HasNoCount()
    {
        EventDto e = Event("Hall A", "Lounge");
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            Zones = [new ZoneCountDto { Name = "Hall A", Capacity = 500, Count = 10 }]
        };

        Assert.All(ZoneStatus.For(e, null), status => Assert.Null(status.Count));
        ZoneStatus lounge = ZoneStatus.For(e, snapshot)[1];
        Assert.Null(lounge.Count);
        Assert.Equal(ZoneLevel.None, lounge.Level);
    }

    // ID-20: only the event's own zones are shown, also when the snapshot names a zone the page's
    // event does not have (e.g. one created in another tab before the page fetched the event)
    [Fact]
    public void For_SnapshotWithAZoneTheEventDoesNotHave_ListsOnlyTheEventsZones()
    {
        EventDto e = Event("Hall A", "Lounge");
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            EventName = "Event",
            Zones =
            [
                new ZoneCountDto { Name = "Hall A", Capacity = 500, Count = 40 },
                new ZoneCountDto { Name = "Other zone", Capacity = 100, Count = 99 },
                new ZoneCountDto { Name = "Lounge", Capacity = null, Count = 7 }
            ]
        };

        IReadOnlyList<ZoneStatus> zones = ZoneStatus.For(e, snapshot);

        Assert.Equal(["Hall A", "Lounge"], zones.Select(zone => zone.Zone.Name));
        Assert.Equal([40, 7], zones.Select(zone => zone.Count));
    }

    // The Api sends one snapshot per running event, named by the event (ID-26)
    [Fact]
    public void IsFor_ComparesTheEventNameIgnoringCase()
    {
        EventDto e = Event();

        Assert.True(ZoneStatus.IsFor(e, Snapshot("EVENT")));
        Assert.False(ZoneStatus.IsFor(e, Snapshot("Another event")));
    }

    [Fact]
    public void ZonesDiffer_SameZonesInAnotherOrderAndCase_IsFalse()
    {
        EventDto e = Event("Hall A", "Lounge");

        Assert.False(ZoneStatus.ZonesDiffer(e, Snapshot("Event", "lounge", "HALL A")));
    }

    // A zone created in another tab is in the snapshot before the page has fetched it
    [Fact]
    public void ZonesDiffer_ZoneAddedOrDeletedElsewhere_IsTrue()
    {
        EventDto e = Event("Hall A");

        Assert.True(ZoneStatus.ZonesDiffer(e, Snapshot("Event", "Hall A", "New zone")));
        Assert.True(ZoneStatus.ZonesDiffer(e, Snapshot("Event")));
    }

    [Fact]
    public void ZoneNamesKey_IsTheSameWhateverTheOrderAndCase()
    {
        Assert.Equal(
            ZoneStatus.ZoneNamesKey(Snapshot("Event", "Hall A", "Lounge")),
            ZoneStatus.ZoneNamesKey(Snapshot("Event", "LOUNGE", "hall a")));
        Assert.NotEqual(
            ZoneStatus.ZoneNamesKey(Snapshot("Event", "Hall A")),
            ZoneStatus.ZoneNamesKey(Snapshot("Event", "Hall A", "Lounge")));
    }

    private static HeatmapSnapshotDto Snapshot(string eventName, params string[] zoneNames)
    {
        return new HeatmapSnapshotDto
        {
            EventName = eventName,
            Zones = zoneNames.Select(name => new ZoneCountDto { Name = name, Capacity = null, Count = 0 }).ToList()
        };
    }

    private static ZoneStatus Single(int? capacity, int count)
    {
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            Zones = [new ZoneCountDto { Name = "Zone", Capacity = capacity, Count = count }]
        };
        return Assert.Single(ZoneStatus.For(Event("Zone"), snapshot));
    }

    private static EventDto Event(params string[] zoneNames)
    {
        return new EventDto
        {
            EventId = Guid.NewGuid(),
            Name = "Event",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(1),
            SendIntervalSeconds = 10,
            Area = [],
            Zones = zoneNames.Select(name => new ZoneDto { ZoneId = Guid.NewGuid(), Name = name, Area = [] }).ToList()
        };
    }
}
