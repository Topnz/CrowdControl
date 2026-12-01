using CrowdControl.Application.RecordHistory;

namespace CrowdControl.Api;

/// <summary>
/// Deletes history entries and ended events older than 24 months (ID-39) at startup and then once a day,
/// so the organizer does not have to do anything.
/// </summary>
public class ExpiredHistoryCleaner(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpiredHistoryCleaner> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(Interval);

        // Run once at startup, so an Api that is restarted often still cleans up
        do
        {
            try
            {
                // A scope per run, so a scoped repository (EF Core) gets a fresh DbContext
                using IServiceScope scope = scopeFactory.CreateScope();
                DeleteExpiredHistoryService service =
                    scope.ServiceProvider.GetRequiredService<DeleteExpiredHistoryService>();
                ExpiredDataDeleted deleted = await service.DeleteExpiredAsync(DateTime.UtcNow, stoppingToken);
                logger.LogInformation(
                    "Slettede {Events} events og {Entries} historikrækker ældre end {Months} måneder",
                    deleted.Events, deleted.HistoryEntries, DeleteExpiredHistoryService.RetentionMonths);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // Tried again at the next run; nothing is lost by waiting a day
                logger.LogError(e, "Gammel historik kunne ikke slettes");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
