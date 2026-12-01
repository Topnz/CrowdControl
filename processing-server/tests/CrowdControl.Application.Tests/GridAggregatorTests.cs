using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests;

public class GridAggregatorTests
{
    [Fact]
    public void Add_TwoPositionsInSameCell_GivesOneCellWithCountTwo()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0.0011, 0.0011);
        aggregator.Add(0.00115, 0.00115);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        GridCell cell = Assert.Single(snapshot.Cells);
        Assert.Equal(2, cell.Count);
    }

    [Fact]
    public void Add_TwoPositionsFarApart_GivesTwoCells()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0.0011, 0.0011);
        aggregator.Add(0.0091, 0.0091);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        Assert.Equal(2, snapshot.Cells.Count);
    }

    [Fact]
    public void Add_PositionInsideZone_CountsInZone()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0.0011, 0.0011);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(1, zone.Count);
    }

    [Fact]
    public void Add_PositionOutsideZone_DoesNotCountInZone()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0.0091, 0.0091);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(0, zone.Count);
    }

    [Fact]
    public void Reset_ClearsCellsAndZoneCounts()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());
        aggregator.Add(0.0011, 0.0011);

        aggregator.Reset();

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        Assert.Empty(snapshot.Cells);
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(0, zone.Count);
    }

    [Fact]
    public void GetSnapshot_ZoneWithoutCapacity_GivesNullCapacity()
    {
        // A zone never changes after it is created, so this event gets a zone without capacity
        Event testEvent = CreateTestEvent(capacity: null);
        GridAggregator aggregator = new GridAggregator(testEvent);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();

        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Null(zone.Capacity);
    }

    // Event from (0, 0) to (0.01, 0.01) with one zone in the lower-left corner
    private static Event CreateTestEvent(int? capacity = 10)
    {
        DateTime start = new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
        Event testEvent = new Event("Test-event", start, start.AddHours(12), 10, Rectangle(0, 0.01, 0, 0.01));
        testEvent.AddZone(new Zone(Guid.NewGuid(), "Test-zone", Rectangle(0, 0.005, 0, 0.005), capacity));
        return testEvent;
    }

    private static Boundary Rectangle(double south, double north, double west, double east)
    {
        return new Boundary(new List<GeoPoint>
        {
            new GeoPoint { Latitude = south, Longitude = west },
            new GeoPoint { Latitude = south, Longitude = east },
            new GeoPoint { Latitude = north, Longitude = east },
            new GeoPoint { Latitude = north, Longitude = west }
        });
    }
}
