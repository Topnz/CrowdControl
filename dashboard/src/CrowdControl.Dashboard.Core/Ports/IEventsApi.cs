using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// The dashboard's access to events and their zones in the Api (contracts/openapi/processing-api.yaml).
/// Implemented by HttpEventsApi (the real Api) and FakeEventsApi (?feed=fake). Every call returns
/// a Task, so a page can wait for the answer and show errors.
/// Create and edit event are still in <see cref="IEventFeed"/> (ID-13/33); they can move here later.
/// </summary>
public interface IEventsApi
{
    /// <summary>
    /// Every event with its area and zones, also ended ones, in no particular order (GET /events,
    /// ID-24). <see cref="State.EventLists"/> splits them into Active Events and Past Events.
    /// </summary>
    Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default);

    /// <summary>One event with its area and zones (GET /events/{eventId}).</summary>
    /// <exception cref="EventNotFoundException">The Api answered 404.</exception>
    Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>Creates a zone in the event (POST /events/{eventId}/zones, ID-25).</summary>
    /// <exception cref="EventNotFoundException">The Api answered 404.</exception>
    /// <exception cref="ApiValidationException">The Api answered 400, e.g. the zone is not inside
    /// the event's area (key "area") or the name is taken (key "name").</exception>
    Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default);
}
