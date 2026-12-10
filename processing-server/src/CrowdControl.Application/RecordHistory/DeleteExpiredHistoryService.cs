using CrowdControl.Application.ManageEvent;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Deletes data older than 24 months (ID-39), without the organizer doing anything.
/// The retention period is fixed and stated on the consent page, so it is not configurable.
/// History entries older than 24 months are deleted, and so are events that ended more than
/// 24 months ago, together with their area, zones and history.
/// </summary>
public class DeleteExpiredHistoryService
{
    /// <summary>
    /// How long history and ended events are kept, in months; also stated on the consent page.
    /// </summary>
    public const int RetentionMonths = 24;

    private readonly IHistoryRepository _history;
    private readonly IEventRepository _events;

    /// <summary>Creates the service for the history and the events in main-db.</summary>
    public DeleteExpiredHistoryService(IHistoryRepository history, IEventRepository events)
    {
        _history = history;
        _events = events;
    }

    /// <summary>
    /// Data exactly 24 months old is kept; only data older than that is deleted. An event counts
    /// from its end time, so a running or recent event is never deleted.
    /// </summary>
    /// <param name="now">The current time in UTC.</param>
    public async Task<ExpiredDataDeleted> DeleteExpiredAsync(DateTime now, CancellationToken ct)
    {
        DateTime cutoff = CutoffFor(now);

        // History first, so the count of deleted entries does not depend on the cascade
        int entries = await _history.DeleteOlderThanAsync(cutoff, ct);
        int events = await _events.DeleteEndedBeforeAsync(cutoff, ct);
        return new ExpiredDataDeleted(events, entries);
    }

    /// <summary>
    /// The moment before which data is deleted: <paramref name="now"/> minus 24 months.
    /// </summary>
    public static DateTime CutoffFor(DateTime now) => now.AddMonths(-RetentionMonths);
}

/// <summary>What one run of <see cref="DeleteExpiredHistoryService"/> deleted.</summary>
/// <param name="Events">Deleted events (their zones and areas went with them).</param>
/// <param name="HistoryEntries">Deleted event and zone history entries.</param>
public record ExpiredDataDeleted(int Events, int HistoryEntries);
