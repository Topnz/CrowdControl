using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

public interface IEventFeed
{
    /// <summary>Sents a new event</summary>
    public void CreateEvent(CreateEventRequestDto createEventRequestDto, CancellationToken cancellationToken);

    public Task<EventDto?> GetEvent(Guid id, CancellationToken cancellationToken = default);
}
