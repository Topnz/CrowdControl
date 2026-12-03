using CrowdControl.Domain;

namespace CrowdControl.Application.ManageEvent;

public interface IEventRepository
{
    /// <summary>Saves a new event and assigns its ID. Fails for an event that already has an ID.</summary>
    Task SaveAsync(Event eventToSave, CancellationToken ct);

    /// <summary>Saves the changes to an event that has already been saved, with the same ID.</summary>
    Task UpdateAsync(Event eventToUpdate, CancellationToken ct);

    Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct);

    /// <summary>Every event with its zones, also ended ones, in no particular order (GET /events, ID-24).</summary>
    Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct);

    Task<Event?> GetEventAsync(Guid id);

    /// <summary>
    /// Deletes one event with its area, zones and history (ID-35), whether it has ended or not.
    /// In main-db the zones and history go with it through ON DELETE CASCADE.
    /// </summary>
    /// <returns>True if the event existed and was deleted, false if no event has that ID.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Deletes every event that ended before <paramref name="cutoff"/>, with its area, zones and
    /// history (ID-39). In main-db the zones and history go with it through ON DELETE CASCADE.
    /// </summary>
    /// <returns>The number of deleted events.</returns>
    Task<int> DeleteEndedBeforeAsync(DateTime cutoff, CancellationToken ct);
}