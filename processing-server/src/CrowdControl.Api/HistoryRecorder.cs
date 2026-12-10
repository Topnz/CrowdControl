using CrowdControl.Application.RecordHistory;

namespace CrowdControl.Api;

/// <summary>
/// Stores the live counts of the running events once per send interval (ID-37). Ticks every
/// second; RecordHistoryService stores only the events whose next moment (the event's start time
/// plus a whole number of send intervals) has come, with that moment as timestamp.
/// </summary>
public class HistoryRecorder(
    IServiceScopeFactory scopeFactory,
    ILogger<HistoryRecorder> logger) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(Tick);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // A scope per tick, so a scoped repository (EF Core) gets a fresh DbContext
                using IServiceScope scope = scopeFactory.CreateScope();
                RecordHistoryService service = scope.ServiceProvider.GetRequiredService<RecordHistoryService>();
                int saved = await service.RecordAsync(DateTime.UtcNow, stoppingToken);
                if (saved > 0)
                {
                    logger.LogDebug("Saved history for {Count} event(s)", saved);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // Not marked as stored, so the moment is tried again at the next tick
                logger.LogError(e, "History could not be saved");
            }
        }
    }
}
