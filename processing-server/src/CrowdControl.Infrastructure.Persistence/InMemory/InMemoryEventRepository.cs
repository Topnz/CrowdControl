using System.Collections.Concurrent;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Database;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

public sealed class InMemoryEventRepository : IEventRepository
{
    private readonly ConcurrentDictionary<Guid, Event> _events = new();
    private readonly object _lock = new();

    /// <summary>
    /// Same rules as EfEventRepository: a new event gets its ID here, an event with an ID replaces
    /// the stored one, and two events cannot share name and start time.
    /// </summary>
    public Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            bool duplicate = _events.Values.Any(stored => stored.Id != eventToSave.Id
                                                          && stored.Name == eventToSave.Name
                                                          && stored.StartTime == eventToSave.StartTime);
            if (duplicate)
            {
                throw new ArgumentException(EfEventRepository.DuplicateMessage, "name");
            }

            if (eventToSave.Id == Guid.Empty)
            {
                eventToSave.AssignId(Guid.CreateVersion7());
            }
            else if (!_events.ContainsKey(eventToSave.Id))
            {
                throw new ArgumentException("Event not found", nameof(eventToSave));
            }

            _events[eventToSave.Id] = eventToSave;
        }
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
