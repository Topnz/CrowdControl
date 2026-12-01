using CrowdControl.Application.RecordHistory;

namespace CrowdControl.Api;

/// <summary>
/// Closes the participant-count window every "History:IntervalSeconds" (default 30) and saves
/// a history entry per event and zone with the server's time as timestamp.
/// The window should be at least as long as the events' send interval, otherwise a participant
/// can fall between two windows.
/// </summary>
public class HistoryRecorder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<HistoryRecorder> logger) : BackgroundService
{
    private const int DefaultIntervalSeconds = 30;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int seconds = configuration.GetValue("History:IntervalSeconds", DefaultIntervalSeconds);
        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));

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
                    logger.LogInformation("Gemte historik for {Count} event(s)", saved);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // The window's counts are lost, but the recorder keeps running for the next window
                logger.LogError(e, "Historik kunne ikke gemmes");
            }
        }
    }
}
