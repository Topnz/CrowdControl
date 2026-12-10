using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// The dashboard's access to an event's history (ID-37): the participant counts the Api stored
/// once per send interval for the event and its zones. Ranges are UTC and half-open: from is
/// included and to is not, so an hour or a day does not overlap the next.
/// </summary>
public interface IHistoryApi
{
    /// <summary>The event's stored moments in the range, oldest first (GET /events/{eventId}/history).</summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>The highest counts in the range (GET /events/{eventId}/history/peaks).</summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    Task<HistoryPeaksDto> GetPeaksAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
