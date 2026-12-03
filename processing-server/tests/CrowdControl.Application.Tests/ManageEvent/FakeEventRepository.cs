using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.ManageEvent;

/// <summary>
/// Test fake of IEventRepository. Application.Tests must not reference Persistence, so the
/// in-memory repository from there is not used. It behaves like the real repositories:
/// SaveAsync assigns the ID and only accepts new events, and UpdateAsync only accepts saved ones.
/// </summary>
internal sealed class FakeEventRepository : IEventRepository
{
    public List<Event> Saved { get; } = [];

    public int UpdateCount { get; private set; }

    public Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        // Throws InvalidOperationException for an event that already has an ID, like the real ones
        eventToSave.AssignId(Guid.NewGuid());
        Saved.Add(eventToSave);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Event eventToUpdate, CancellationToken ct)
    {
        int index = Saved.FindIndex(storedEvent => storedEvent.Id == eventToUpdate.Id);
        if (index == -1)
        {
            throw new InvalidOperationException($"Event {eventToUpdate.Id} has not been saved.");
        }

        Saved[index] = eventToUpdate;
        UpdateCount++;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        IReadOnlyList<Event> active = Saved.Where(storedEvent => storedEvent.EndTime > now).ToList();
        return Task.FromResult(active);
    }

    public Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct)
    {
        IReadOnlyList<Event> all = Saved.ToList();
        return Task.FromResult(all);
    }

    public Task<Event?> GetEventAsync(Guid id)
    {
        return Task.FromResult(Saved.FirstOrDefault(storedEvent => storedEvent.Id == id));
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        return Task.FromResult(Saved.RemoveAll(storedEvent => storedEvent.Id == id) > 0);
    }

    public Task<int> DeleteEndedBeforeAsync(DateTime cutoff, CancellationToken ct)
    {
        return Task.FromResult(Saved.RemoveAll(storedEvent => storedEvent.EndTime < cutoff));
    }
}
