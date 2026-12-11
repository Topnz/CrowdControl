namespace CrowdControl.Api.Contracts;

/// <summary>
/// Heatmap snapshot as sent to the dashboard via SignalR (HeatmapUpdated) and GET /heatmap.
/// Must match contracts/schemas/signalr/HeatmapSnapshot.v1.json.
/// </summary>
public class HeatmapSnapshotDto
{
    /// <summary>
    /// The event's name; the dashboard matches snapshots to its event by it (no eventId in v1).
    /// </summary>
    public string EventName { get; set; } = "";
    /// <summary>When the snapshot was made (UTC).</summary>
    public DateTime Timestamp { get; set; }
    /// <summary>The latitude of the grid's south-west corner.</summary>
    public double MinLat { get; set; }
    /// <summary>The longitude of the grid's south-west corner.</summary>
    public double MinLon { get; set; }
    /// <summary>A cell's height in degrees of latitude.</summary>
    public double CellSizeLat { get; set; }
    /// <summary>A cell's width in degrees of longitude.</summary>
    public double CellSizeLon { get; set; }
    /// <summary>The cells with participants; the dashboard adds them up into the event area's total.</summary>
    public List<CellDto> Cells { get; set; } = new List<CellDto>();
    /// <summary>The participants in each zone.</summary>
    public List<ZoneCountDto> Zones { get; set; } = new List<ZoneCountDto>();
}
