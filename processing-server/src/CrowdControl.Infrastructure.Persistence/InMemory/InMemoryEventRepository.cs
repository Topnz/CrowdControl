using System.Collections.Concurrent;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Database;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// <summary>
/// Keeps events in memory for the lifetime of the Api (Persistence:Mode = InMemory). Deleting an
/// event also deletes its history in <see cref="InMemoryHistoryRepository"/>, like the cascade in
/// main-db, so both modes behave the same.
/// </summary>
public sealed class InMemoryEventRepository(InMemoryHistoryRepository history) : IEventRepository
{
    private readonly ConcurrentDictionary<Guid, Event> _events = new();
    private readonly object _lock = new();

    /// <summary>With its own history repository, for tests that only need events.</summary>
    public InMemoryEventRepository() : this(new InMemoryHistoryRepository())
    {
    }

    // Same rules as EfEventRepository: SaveAsync is only for new events (it assigns the ID),
    // UpdateAsync only for saved ones, and two events cannot share name and start time.
    /// <inheritdoc />
    public Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            ThrowIfDuplicate(eventToSave);
            eventToSave.AssignId(Guid.CreateVersion7());
            _events[eventToSave.Id] = eventToSave;
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UpdateAsync(Event eventToUpdate, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            if (!_events.ContainsKey(eventToUpdate.Id))
            {
                throw new InvalidOperationException($"Event {eventToUpdate.Id} has not been saved.");
            }
            ThrowIfDuplicate(eventToUpdate);

            // The stored object is usually the same instance the caller changed; storing it again
            // keeps this correct if the caller worked on a copy
            _events[eventToUpdate.Id] = eventToUpdate;

            // A zone removed from the event (ID-36) loses its history, like ON DELETE CASCADE in
            // main-db. The stored object may be the changed instance itself, so the removed zones
            // cannot be found by comparing; instead every zone history not belonging to a stored
            // event's zone is removed.
            history.DeleteZonesNotIn(_events.Values.SelectMany(stored => stored.Zones).Select(zone => zone.Id));
        }
        return Task.CompletedTask;
    }

    private void ThrowIfDuplicate(Event candidate)
    {
        bool duplicate = _events.Values.Any(stored => stored.Id != candidate.Id
                                                      && stored.Name == candidate.Name
                                                      && stored.StartTime == candidate.StartTime);
        if (duplicate)
        {
            throw new ArgumentException(EfEventRepository.DuplicateMessage, "name");
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<Event> active = _events.Values
            .Where(storedEvent => storedEvent.EndTime > now)
            .ToList();

        return Task.FromResult(active);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<Event> all = _events.Values.ToList();
        return Task.FromResult(all);
    }

    /// <inheritdoc />
    public Task<Event?> GetEventAsync(Guid id)
    {
        return Task.FromResult(_events.GetValueOrDefault(id));
    }

    // The zones live inside the Event object, so they go with it (ID-35). The history of the
    // event and of its zones is removed from the history repository, as the cascade does in main-db.
    /// <inheritdoc />
    public Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            if (!_events.TryRemove(id, out Event? deletedEvent))
            {
                return Task.FromResult(false);
            }

            history.DeleteForEvent(deletedEvent.Id, deletedEvent.Zones.Select(zone => zone.Id));
            return Task.FromResult(true);
        }
    }

    // The zones live inside the Event object, so they go with it. The event's history is in
    // InMemoryHistoryRepository and is removed there by its timestamp, which is before the end time.
    /// <inheritdoc />
    public Task<int> DeleteEndedBeforeAsync(DateTime cutoff, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        lock (_lock)
        {
            List<Guid> expired = _events.Values
                .Where(storedEvent => storedEvent.EndTime < cutoff)
                .Select(storedEvent => storedEvent.Id)
                .ToList();
            foreach (Guid id in expired)
            {
                _events.TryRemove(id, out _);
            }
            return Task.FromResult(expired.Count);
        }
    }
}
