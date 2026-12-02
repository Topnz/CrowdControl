using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// The dashboard's access to an event's history (ID-37, ID-38): participant counts for the event
/// and its zones over time. PROVISIONAL: the Api has no history endpoint with fields yet
/// (HeatmapHistory is "TODO" in processing-api.yaml), so only FakeHistoryApi (?feed=fake) answers;
/// against the real Api, UnavailableHistoryApi throws <see cref="NotSupportedException"/>.
/// </summary>
public interface IHistoryApi
{
    /// <summary>The event's entries from <paramref name="from"/> to <paramref name="to"/> (UTC, both included), oldest first.</summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    /// <exception cref="NotSupportedException">The Api cannot give history yet.</exception>
    Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
