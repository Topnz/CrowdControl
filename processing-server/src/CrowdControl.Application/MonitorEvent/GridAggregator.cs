using CrowdControl.Domain;

namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// Places positions in grid cells over one event's area and counts them per zone, for one
/// snapshot (CLAUDE.md §1.3). LiveEventMonitor makes a new aggregator per running event for every
/// snapshot and adds each participant's latest position once, so the counts are participants.
/// Zones are decided with <see cref="Boundary.Contains"/>, not with the grid.
/// </summary>
public class GridAggregator
{
    private readonly string _eventName;
    private readonly IReadOnlyList<Zone> _zones;

    private readonly double _minLat;
    private readonly double _minLon;
    private readonly double _cellSizeLat;
    private readonly double _cellSizeLon;

    private readonly List<GridCell> _cells = new List<GridCell>();
    private readonly List<ZoneCount> _zoneCounts = new List<ZoneCount>();
    private readonly object _lock = new object();

    /// <summary>
    /// Creates an empty grid whose origin is the south-west corner of the event's bounding box.
    /// The default cell size is fixed: 0.0002° of latitude × 0.00035° of longitude, about
    /// 22 × 22 m at 55° N, so a larger event gets more cells, not larger ones.
    /// </summary>
    public GridAggregator(Event monitoredEvent, double cellSizeLat = 0.0002, double cellSizeLon = 0.00035)
    {
        _eventName = monitoredEvent.Name;
        _cellSizeLat = cellSizeLat;
        _cellSizeLon = cellSizeLon;

        // A copy: the event may get a zone while the aggregator is in use (ID-26), and the zone
        // counts below must stay in step with these zones
        _zones = monitoredEvent.Zones.ToList();

        // the grid is built from the lower-left corner 
        _minLat = double.MaxValue;
        _minLon = double.MaxValue;
        IReadOnlyList<GeoPoint> corners = monitoredEvent.Perimeter.GeoPoints;
        for (int i = 0; i < corners.Count; i++)
        {
            if (corners[i].Latitude < _minLat)
            {
                _minLat = corners[i].Latitude;
            }
            if (corners[i].Longitude < _minLon)
            {
                _minLon = corners[i].Longitude;
            }
        }

        for (int i = 0; i < _zones.Count; i++)
        {
            ZoneCount zoneCount = new ZoneCount();
            zoneCount.Name = _zones[i].Name;
            zoneCount.Capacity = _zones[i].Capacity;
            zoneCount.Count = 0;
            _zoneCounts.Add(zoneCount);
        }
    }

    /// <summary>
    /// Places a position in its cell and counts it in every zone it lies in; a position on a shared
    /// edge or in overlapping zones counts in each.
    /// </summary>
    public void Add(double latitude, double longitude)
    {
        int x = (int)Math.Floor((longitude - _minLon) / _cellSizeLon);
        int y = (int)Math.Floor((latitude - _minLat) / _cellSizeLat);

        GeoPoint point = new GeoPoint { Latitude = latitude, Longitude = longitude };

        lock (_lock)
        {
            bool cellFound = false;
            for (int i = 0; i < _cells.Count; i++)
            {
                if (_cells[i].X == x && _cells[i].Y == y)
                {
                    _cells[i].Count++;
                    cellFound = true;
                    break;
                }
            }

            if (cellFound == false)
            {
                GridCell newCell = new GridCell();
                newCell.X = x;
                newCell.Y = y;
                newCell.Count = 1;
                _cells.Add(newCell);
            }

            // The domain's rule decides which zones the position lies in; zones are only handled
            // in processing-server (the zoneIds from ingestion-server are not used). A position
            // in overlapping zones, or on an edge two zones share, counts in each of them.
            for (int i = 0; i < _zones.Count; i++)
            {
                if (_zones[i].Boundary.Contains(point))
                {
                    _zoneCounts[i].Count++;
                }
            }
        }
    }

    /// <summary>A copy of the cells with positions and of the zone counts, made now.</summary>
    public HeatmapSnapshot GetSnapshot()
    {
        HeatmapSnapshot snapshot = new HeatmapSnapshot();
        snapshot.EventName = _eventName;
        snapshot.Timestamp = DateTime.UtcNow;
        snapshot.MinLat = _minLat;
        snapshot.MinLon = _minLon;
        snapshot.CellSizeLat = _cellSizeLat;
        snapshot.CellSizeLon = _cellSizeLon;

        lock (_lock)
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                GridCell copy = new GridCell();
                copy.X = _cells[i].X;
                copy.Y = _cells[i].Y;
                copy.Count = _cells[i].Count;
                snapshot.Cells.Add(copy);
            }

            for (int i = 0; i < _zoneCounts.Count; i++)
            {
                ZoneCount copy = new ZoneCount();
                copy.Name = _zoneCounts[i].Name;
                copy.Capacity = _zoneCounts[i].Capacity;
                copy.Count = _zoneCounts[i].Count;
                snapshot.Zones.Add(copy);
            }
        }

        return snapshot;
    }
}
