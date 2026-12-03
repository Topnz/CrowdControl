using CrowdControl.Domain;

namespace CrowdControl.Application.MonitorEvent;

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


    // Without an event: the grid starts at (0, 0), so all positions from the queue can be placed, and there are no zones
    public GridAggregator(string eventName, double cellSizeLat = 0.0002, double cellSizeLon = 0.00035)
    {
        _eventName = eventName;
        _cellSizeLat = cellSizeLat;
        _cellSizeLon = cellSizeLon;
        _zones = new List<Zone>();
        _minLat = 0;
        _minLon = 0;
    }

    // Lat = 0.0002 and Lon = 0.00035 make squares of roughly 22 metres according to the AI; not sure these are actually the right numbers.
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

    public void Reset()
    {
        lock (_lock)
        {
            _cells.Clear();

            for (int i = 0; i < _zoneCounts.Count; i++)
            {
                _zoneCounts[i].Count = 0;
            }
        }
    }
}
