using CrowdControl.Api.Contracts;
using CrowdControl.Application.MonitorEvent;
using Microsoft.AspNetCore.SignalR;

namespace CrowdControl.Api.Hubs;

/// <summary>
/// Sends one HeatmapUpdated per running event to all dashboards every 3 seconds (ID-17, ID-26).
/// The payload is HeatmapSnapshot.v1; the dashboard tells the events apart by eventName until
/// v2 adds an eventId.
/// </summary>
public class HeatmapBroadcaster(
    IServiceScopeFactory scopeFactory,
    IHubContext<HeatmapHub> hub,
    LatestHeatmap latest,
    ILogger<HeatmapBroadcaster> logger) : BackgroundService
{
    // 3 seconds, because that is what was counted with P and T's Cloudflare link
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LoadActiveEventsAsync(stoppingToken);

        using PeriodicTimer timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // A scope per tick, so a scoped repository (EF Core) gets a fresh DbContext
                using IServiceScope scope = scopeFactory.CreateScope();
                LiveOverviewService service = scope.ServiceProvider.GetRequiredService<LiveOverviewService>();
                IReadOnlyList<HeatmapSnapshot> snapshots = await service.TakeSnapshotsAsync(DateTime.UtcNow, stoppingToken);

                foreach (HeatmapSnapshot snapshot in snapshots)
                {
                    HeatmapSnapshotDto dto = snapshot.ToDto();
                    // GET /heatmap returns the last one sent; it cannot pick an event before v2
                    latest.Snapshot = dto;
                    await hub.Clients.All.SendAsync("HeatmapUpdated", dto, stoppingToken);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // E.g. main-db down: this tick is skipped, the next one tries again
                logger.LogError(e, "Could not send the live overview");
            }
        }
    }

    private async Task LoadActiveEventsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using IServiceScope scope = scopeFactory.CreateScope();
            LiveOverviewService service = scope.ServiceProvider.GetRequiredService<LiveOverviewService>();
            await service.LoadActiveEventsAsync(DateTime.UtcNow, stoppingToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Events are still loaded when their first position arrives
            logger.LogError(e, "Could not fetch the running events for the live overview");
        }
    }
}
