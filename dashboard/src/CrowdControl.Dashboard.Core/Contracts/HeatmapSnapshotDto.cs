namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// Heatmap snapshot received from processing-server via SignalR (HeatmapUpdated) and GET /heatmap.
/// Written by hand against contracts/schemas/signalr/HeatmapSnapshot.v1.json; there is
/// deliberately no project reference to processing-server.
/// </summary>
public class HeatmapSnapshotDto
{
    /// <summary>
    /// The event's name; the dashboard matches snapshots to its page by it (v1 has no event ID).
    /// </summary>
    public string EventName { get; set; } = "";
    /// <summary>When the snapshot was made (UTC).</summary>
    public DateTime Timestamp { get; set; }
    /// <summary>The latitude of the grid's origin.</summary>
    public double MinLat { get; set; }
    /// <summary>The longitude of the grid's origin.</summary>
    public double MinLon { get; set; }
    /// <summary>A cell's height in degrees of latitude.</summary>
    public double CellSizeLat { get; set; }
    /// <summary>A cell's width in degrees of longitude.</summary>
    public double CellSizeLon { get; set; }
    /// <summary>The cells with participants; added up into the event area's total (ID-17).</summary>
    public List<CellDto> Cells { get; set; } = new List<CellDto>();
    /// <summary>The participants in each zone.</summary>
    public List<ZoneCountDto> Zones { get; set; } = new List<ZoneCountDto>();
}
