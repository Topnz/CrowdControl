using CrowdControl.Api.Contracts;

namespace CrowdControl.Api.Hubs;

/// <summary>The last snapshot HeatmapBroadcaster sent, kept for GET /heatmap. A singleton.</summary>
public class LatestHeatmap
{
    /// <summary>The last snapshot, or null before the first one.</summary>
    public HeatmapSnapshotDto? Snapshot { get; set; }
}
