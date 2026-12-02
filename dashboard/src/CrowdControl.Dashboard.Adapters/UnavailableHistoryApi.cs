using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IHistoryApi"/> against the real Api until it has a history endpoint with fields
/// (HeatmapHistory is "TODO" in processing-api.yaml, ID-37/38): always throws, so the History page
/// can say so. Replace it with an HTTP adapter once the contract is agreed.
/// </summary>
public class UnavailableHistoryApi : IHistoryApi
{
    public Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("The Api has no history endpoint yet (ID-37/38).");
    }
}
