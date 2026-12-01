namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Deletes history entries older than 24 months (ID-39), without the organizer doing anything.
/// The retention period is fixed and stated on the consent page, so it is not configurable.
/// Only the participant counts are deleted; the events themselves are kept.
/// </summary>
public class DeleteExpiredHistoryService
{
    public const int RetentionMonths = 24;

    private readonly IHistoryRepository _repository;

    public DeleteExpiredHistoryService(IHistoryRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Entries exactly 24 months old are kept; only entries older than that are deleted.
    /// </summary>
    /// <param name="now">The current time in UTC.</param>
    /// <returns>The number of deleted entries.</returns>
    public Task<int> DeleteExpiredAsync(DateTime now, CancellationToken ct)
    {
        return _repository.DeleteOlderThanAsync(CutoffFor(now), ct);
    }

    public static DateTime CutoffFor(DateTime now) => now.AddMonths(-RetentionMonths);
}
