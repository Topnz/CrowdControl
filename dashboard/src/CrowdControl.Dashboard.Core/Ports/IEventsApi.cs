using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// The dashboard's access to events and their zones in the Api (contracts/openapi/processing-api.yaml).
/// Implemented by HttpEventsApi (the real Api) and FakeEventsApi (?feed=fake). Every call returns
/// a Task, so a page can wait for the answer and show errors.
/// </summary>
public interface IEventsApi
{
    /// <summary>
    /// Every event with its area and zones, also ended ones, in no particular order (GET /events,
    /// ID-24). <see cref="State.EventLists"/> splits them into Active Events and Past Events.
    /// </summary>
    Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates an event (POST /events, ID-13). Returns the event as the Api stored it, with its ID.</summary>
    /// <exception cref="ApiValidationException">The Api answered 400, e.g. the end time is not in
    /// the future or not after the start time, or an event with the same name and start time exists.</exception>
    /// <exception cref="HttpRequestException">Any other failure, including a 404.</exception>
    Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>One event with its area and zones (GET /events/{eventId}).</summary>
    /// <exception cref="EventNotFoundException">The Api answered 404.</exception>
    Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>Creates a zone in the event (POST /events/{eventId}/zones, ID-25).</summary>
    /// <exception cref="EventNotFoundException">The Api answered 404.</exception>
    /// <exception cref="ApiValidationException">The Api answered 400, e.g. the zone is not inside
    /// the event's area (key "area") or the name is taken (key "name").</exception>
    Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Changes an event's name, times, send interval and area (PUT /events/{eventId}, ID-33).
    /// The zones are kept. Returns the event as the Api stored it.</summary>
    /// <exception cref="EventNotFoundException">The Api answered 404.</exception>
    /// <exception cref="ApiValidationException">The Api answered 400, e.g. the end time is not
    /// after the start time, or the new area leaves a zone outside.</exception>
    Task<EventDto> EditEventAsync(Guid eventId, EditEventRequestDto request, CancellationToken cancellationToken = default);
}
