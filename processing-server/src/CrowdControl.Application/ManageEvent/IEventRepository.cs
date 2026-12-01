using CrowdControl.Domain;

namespace CrowdControl.Application.ManageEvent;

public interface IEventRepository
{
    /// <summary>Saves a new event and assigns its ID. Fails for an event that already has an ID.</summary>
    Task SaveAsync(Event eventToSave, CancellationToken ct);

    /// <summary>Saves the changes to an event that has already been saved, with the same ID.</summary>
    Task UpdateAsync(Event eventToUpdate, CancellationToken ct);

    Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct);

    Task<Event?> GetEventAsync(Guid id);
}