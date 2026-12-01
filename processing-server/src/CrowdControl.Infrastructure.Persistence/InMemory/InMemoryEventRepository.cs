using System.Collections.Concurrent;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

public sealed class InMemoryEventRepository : IEventRepository
{
    private readonly ConcurrentDictionary<Guid, Event> _events = new();
    
    public Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        
        eventToSave.AssignId(Guid.CreateVersion7());
        
        return _events.TryAdd(eventToSave.Id, eventToSave)
            ? Task.CompletedTask
            : throw new InvalidOperationException($"Event {eventToSave.Id} already exists.");
    }

    public Task UpdateAsync(Event eventToUpdate, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!_events.ContainsKey(eventToUpdate.Id))
        {
            throw new InvalidOperationException($"Event {eventToUpdate.Id} has not been saved.");
        }

        // The stored object is usually the same instance the caller changed; storing it again
        // keeps this correct if the caller worked on a copy
        _events[eventToUpdate.Id] = eventToUpdate;

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<Event> active = _events.Values
            .Where(storedEvent => storedEvent.EndTime > now)
            .ToList();
        
        return Task.FromResult(active);
    }

    public Task<Event?> GetEventAsync(Guid id)
    {
        return Task.FromResult(_events.GetValueOrDefault(id));
    }
}