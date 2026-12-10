using Microsoft.AspNetCore.SignalR;

namespace CrowdControl.Api.Hubs;

/// <summary>
/// The SignalR hub at /hubs/heatmap. The server only pushes (HeatmapUpdated, sent by
/// HeatmapBroadcaster); clients call nothing. It needs a token like the controllers.
/// </summary>
public class HeatmapHub : Hub
{
}
