using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

public interface IEventFeed
{
    /// <summary>Edits event</summary>
    public void EditEvent(EditEventRequestDto editEventRequestDto, CancellationToken cancellationToken);

    public Task<EventDto?> GetEvent(Guid id, CancellationToken cancellationToken = default);
}
