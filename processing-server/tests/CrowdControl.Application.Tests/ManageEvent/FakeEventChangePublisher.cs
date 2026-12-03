using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.ManageEvent;

/// <summary>Test fake of IEventChangePublisher: records what would have been published.</summary>
internal sealed class FakeEventChangePublisher : IEventChangePublisher
{
    public List<Event> Created { get; } = [];

    public List<Event> Updated { get; } = [];

    public List<Guid> Deleted { get; } = [];

    public Task PublishCreatedAsync(Event createdEvent, CancellationToken ct)
    {
        Created.Add(createdEvent);
        return Task.CompletedTask;
    }

    public Task PublishUpdatedAsync(Event updatedEvent, CancellationToken ct)
    {
        Updated.Add(updatedEvent);
        return Task.CompletedTask;
    }

    public Task PublishDeletedAsync(Guid eventId, CancellationToken ct)
    {
        Deleted.Add(eventId);
        return Task.CompletedTask;
    }
}
