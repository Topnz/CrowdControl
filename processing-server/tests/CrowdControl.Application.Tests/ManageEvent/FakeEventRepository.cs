using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using Xunit.Sdk;

namespace CrowdControl.Application.Tests.ManageEvent;

/// <summary>
/// Test fake of IEventRepository. Application.Tests must not reference Persistence, so the
/// in-memory repository from there is not used. Like the real repositories, it assigns the ID
/// when an event is saved.
/// </summary>
internal sealed class FakeEventRepository : IEventRepository
{
    public List<Event> Saved { get; } = [];

    public Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        if (eventToSave.Id==Guid.Empty)
        {
            eventToSave.AssignId(Guid.NewGuid());
            Saved.Add(eventToSave);
            return Task.CompletedTask;
        }
        else
        {
            int index = Saved.FindIndex(e => e.Id == eventToSave.Id);
            if(index == -1)
            {
                throw new ArgumentException("Event not found", nameof(eventToSave.Id));
            }
            Saved[index] = eventToSave;
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        IReadOnlyList<Event> active = Saved.Where(storedEvent => storedEvent.EndTime > now).ToList();
        return Task.FromResult(active);
    }

    public Task<Event?> GetEventAsync(Guid id)
    {
        return Task.FromResult(Saved.FirstOrDefault(e => e.Id == id));
    }
}
