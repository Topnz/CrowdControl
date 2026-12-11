namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// The live counts of one event at a moment (grid cells and zones), produced by
/// <see cref="GridAggregator"/>.
/// Independent of how it is sent; the Api maps it to its own DTO.
/// </summary>
public class HeatmapSnapshot
{
    /// <summary>The event's name.</summary>
    public string EventName { get; set; } = "";
    /// <summary>When the snapshot was made (UTC).</summary>
    public DateTime Timestamp { get; set; }

    // Grid origin (south-west corner of cell 0, 0) and cell size in degrees
    /// <summary>The latitude of the grid's origin (the south-west corner of cell 0, 0).</summary>
    public double MinLat { get; set; }
    /// <summary>The longitude of the grid's origin.</summary>
    public double MinLon { get; set; }
    /// <summary>A cell's height in degrees of latitude.</summary>
    public double CellSizeLat { get; set; }
    /// <summary>A cell's width in degrees of longitude.</summary>
    public double CellSizeLon { get; set; }

    /// <summary>The cells with participants.</summary>
    public List<GridCell> Cells { get; set; } = new List<GridCell>();
    /// <summary>The participants in each of the event's zones, in the event's order.</summary>
    public List<ZoneCount> Zones { get; set; } = new List<ZoneCount>();
}
