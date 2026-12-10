using CrowdControl.Api.Contracts;
using CrowdControl.Api.Hubs;
using Microsoft.AspNetCore.Mvc;

namespace CrowdControl.Api.Controllers;

/// <summary>
/// GET /heatmap: the last snapshot the broadcaster sent. The dashboard does not use it (it gets
/// snapshots over SignalR); it is kept for manual checks and a test.
/// </summary>
[ApiController]
[Route("heatmap")]
public class HeatmapController : ControllerBase
{
    private readonly LatestHeatmap _latest;

    /// <summary>Creates the controller with the store of the last snapshot.</summary>
    public HeatmapController(LatestHeatmap latest)
    {
        _latest = latest;
    }

    /// <summary>200 with the last snapshot, or 204 before the first one is sent.</summary>
    [HttpGet]
    public ActionResult<HeatmapSnapshotDto> GetSnapshot()
    {
        // No snapshot until the broadcaster has run for the first time (after 3 seconds)
        if (_latest.Snapshot == null)
        {
            return NoContent();
        }

        return _latest.Snapshot;
    }
}
