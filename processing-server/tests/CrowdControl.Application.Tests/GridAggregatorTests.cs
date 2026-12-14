using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests;

public class GridAggregatorTests
{
    [Fact]
    public void GetSnapshot_NoPositions_GivesNoCellsAndZeroInEveryZone()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();

        Assert.Empty(snapshot.Cells);
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(0, zone.Count);
    }

    // The grid starts in the area's south-west corner, so a position there is in cell (0, 0)
    [Fact]
    public void Add_OnePositionInTheSouthWestCorner_GivesCellZeroZeroWithCountOne()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0, 0);

        GridCell cell = Assert.Single(aggregator.GetSnapshot().Cells);
        Assert.Equal((0, 0, 1), (cell.X, cell.Y, cell.Count));
    }

    // A position exactly on a cell's south or west edge belongs to that cell, not the one before it
    [Fact]
    public void Add_PositionsJustBeforeAndOnACellEdge_GoInNeighbouringCells()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent(), cellSizeLat: 0.001, cellSizeLon: 0.002);

        aggregator.Add(0.000999, 0.001999);
        aggregator.Add(0.001, 0.002);

        List<GridCell> cells = aggregator.GetSnapshot().Cells.OrderBy(cell => cell.X).ToList();
        Assert.Equal(2, cells.Count);
        Assert.Equal((0, 0), (cells[0].X, cells[0].Y));
        Assert.Equal((1, 1), (cells[1].X, cells[1].Y));
    }

    // The origin is the bounding box's south-west corner, also when no corner of the area lies there
    [Fact]
    public void GetSnapshot_AreaWithoutASouthWestCorner_HasItsOriginInTheBoundingBoxsCorner()
    {
        DateTime start = new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
        Boundary triangle = new Boundary(new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.0, Longitude = 12.005 },
            new GeoPoint { Latitude = 55.01, Longitude = 12.01 },
            new GeoPoint { Latitude = 55.005, Longitude = 12.0 }
        });
        GridAggregator aggregator = new GridAggregator(new Event("Trekant", start, start.AddHours(12), 10, triangle));

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();

        Assert.Equal(55.0, snapshot.MinLat);
        Assert.Equal(12.0, snapshot.MinLon);
    }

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

    // Zones may overlap (ID-25, decision 3), so a participant in the overlap counts in both
    [Fact]
    public void Add_PositionWhereTwoZonesOverlap_CountsInBothZones()
    {
        DateTime start = new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
        Event testEvent = new Event("Test-event", start, start.AddHours(12), 10, Rectangle(0, 0.01, 0, 0.01));
        testEvent.AddZone(new Zone(Guid.NewGuid(), "Foran scenen", Rectangle(0, 0.005, 0, 0.005)));
        testEvent.AddZone(new Zone(Guid.NewGuid(), "Hele pladsen", Rectangle(0, 0.008, 0, 0.008)));
        GridAggregator aggregator = new GridAggregator(testEvent);

        aggregator.Add(0.002, 0.002);
        aggregator.Add(0.007, 0.007);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        Assert.Equal(1, snapshot.Zones.Single(zone => zone.Name == "Foran scenen").Count);
        Assert.Equal(2, snapshot.Zones.Single(zone => zone.Name == "Hele pladsen").Count);
    }

    // A position exactly on a zone's edge counts as inside (Boundary.Contains, ID-25 decision 2)
    [Fact]
    public void Add_PositionOnTheZonesEdge_CountsInZone()
    {
        GridAggregator aggregator = new GridAggregator(CreateTestEvent());

        aggregator.Add(0.005, 0.0025);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(1, zone.Count);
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

    // ID-27: the capacity travels in the snapshot, so the dashboard can colour the zone and show the circles
    [Fact]
    public void GetSnapshot_ZoneWithCapacity_GivesItsCapacityAndCount()
    {
        Event testEvent = CreateTestEvent(capacity: 2);
        GridAggregator aggregator = new GridAggregator(testEvent);
        aggregator.Add(0.001, 0.001);
        aggregator.Add(0.002, 0.002);
        aggregator.Add(0.003, 0.003);

        HeatmapSnapshot snapshot = aggregator.GetSnapshot();

        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(2, zone.Capacity);
        Assert.Equal(3, zone.Count);   // over the capacity: counted as it is, the dashboard marks it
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
