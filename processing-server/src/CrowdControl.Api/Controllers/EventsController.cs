using CrowdControl.Api.Contracts;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CrowdControl.Api.Controllers;

/// <summary>
/// Creates events (ID-13), gets, edits (ID-33) and deletes (ID-35) one event, creates zones in an
/// event (ID-25), edits (ID-34) and deletes them (ID-36), lists every event for the dashboard (ID-24) and lists
/// the events that have not ended yet, which ingestion-server fetches at startup. Follows
/// contracts/openapi/processing-api.yaml. ArgumentException (invalid input) becomes a 400, and
/// EventNotFoundException and ZoneNotFoundException a 404.
/// </summary>
[ApiController]
[Route("events")]
public class EventsController(EventService eventService) : ControllerBase
{
    /// <summary>
    /// Every event with its zones, also ended ones, for the dashboard's Active Events and
    /// Past Events (ID-24). The dashboard splits and sorts them by their times.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<EventDto>>> ListEvents(CancellationToken ct)
    {
        IReadOnlyList<Event> events = await eventService.GetAllAsync(ct);

        return Ok(events.Select(existingEvent => existingEvent.ToDto()).ToList());
    }

    /// <summary>
    /// POST /events (ID-13): 201 with the saved event and its Location, 400 naming the field for a
    /// broken rule. The event is published as event.created.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<EventDto>> CreateEvent(CreateEventRequestDto request, CancellationToken ct)
    {
        // The attributes on the DTO are checked by [ApiController] before this method runs.
        // The rules that need the domain (end after start, end in the future, valid points)
        // throw ArgumentException, which becomes a 400 here instead of a 500.
        try
        {
            Event createdEvent = await eventService.CreateAsync(
                request.Name,
                request.StartTime.UtcDateTime,
                request.EndTime.UtcDateTime,
                request.SendIntervalSeconds,
                request.Area.Select(point => point.ToDomain()),
                ct);

            return Created($"/events/{createdEvent.Id}", createdEvent.ToDto());
        }
        catch (ArgumentException exception)
        {
            ModelStateDictionary errors = new ModelStateDictionary();
            errors.AddModelError(exception.ParamName ?? string.Empty, MessageWithoutParameterName(exception));
            return ValidationProblem(errors);
        }
    }

    // ":guid" like the other routes with an ID, so a path that is not a GUID gives 404 as documented
    /// <summary>
    /// PUT /events/{eventId} (ID-33): 200 with the changed event (ID and zones kept), 400 naming the
    /// field, 404 for an unknown event. Published as event.updated.
    /// </summary>
    [HttpPut("{eventId:guid}")]
    public async Task<ActionResult<EventDto>> EditEvent(Guid eventId, EditEventRequestDto request, CancellationToken ct)
    {
        // The attributes on the DTO are checked by [ApiController] before this method runs.
        // The rules that need the domain (end after start, end in the future, valid points)
        // throw ArgumentException, which becomes a 400 here instead of a 500.
        try
        {
            Event editEvent = await eventService.EditAsync(
                eventId,
                request.Name,
                request.StartTime.UtcDateTime,
                request.EndTime.UtcDateTime,
                request.SendIntervalSeconds,
                request.Area.Select(point => point.ToDomain()),
                ct);

            return Ok(editEvent.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            ModelStateDictionary errors = new ModelStateDictionary();
            errors.AddModelError(exception.ParamName ?? string.Empty, MessageWithoutParameterName(exception));
            return ValidationProblem(errors);
        }
    }

    // ":guid" makes the route only match an ID, so GET /events/active still reaches GetActiveEvents
    /// <summary>
    /// GET /events/{eventId}: 200 with the event and its zones, 404 for an unknown event.
    /// </summary>
    [HttpGet("{eventId:guid}")]
    public async Task<ActionResult<EventDto>> GetEvent(Guid eventId, CancellationToken ct)
    {
        try
        {
            Event existingEvent = await eventService.GetEventAsync(eventId, ct);
            return Ok(existingEvent.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
    }

    /// <summary>
    /// Deletes an event with its area, zones and history (ID-35), whether it has ended or not.
    /// 204 without a body; 404 when the event does not exist. Ingestion-server is told through
    /// EventDeleted on RabbitMQ, so it stops accepting positions for the event.
    /// </summary>
    [HttpDelete("{eventId:guid}")]
    public async Task<IActionResult> DeleteEvent(Guid eventId, CancellationToken ct)
    {
        try
        {
            await eventService.DeleteAsync(eventId, ct);
            return NoContent();
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
    }

    /// <summary>
    /// Creates a zone in an event (ID-25). 201 with the zone; 400 when the name is empty, there
    /// are fewer than 3 points (both checked by the DTO's attributes), the zone is not inside the
    /// event's area (key "area") or the name is taken (key "name"); 404 when the event does not exist.
    /// </summary>
    [HttpPost("{eventId:guid}/zones")]
    public async Task<ActionResult<ZoneDto>> CreateZone(Guid eventId, CreateZoneRequestDto request, CancellationToken ct)
    {
        try
        {
            Zone createdZone = await eventService.AddZoneAsync(
                eventId,
                request.Name,
                request.Area.Select(point => point.ToDomain()),
                request.Capacity,
                ct);

            return Created($"/events/{eventId}/zones/{createdZone.Id}", createdZone.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            ModelStateDictionary errors = new ModelStateDictionary();
            errors.AddModelError(exception.ParamName ?? string.Empty, MessageWithoutParameterName(exception));
            return ValidationProblem(errors);
        }
    }

    /// <summary>
    /// Edits a zone (ID-34). 200 with the zone; 400 as for creating one; 404 "Event not found" or
    /// "Zone not found".
    /// </summary>
    [HttpPut("{eventId:guid}/zones/{zoneId:guid}")]
    public async Task<ActionResult<ZoneDto>> EditZone(Guid eventId, Guid zoneId, EditZoneRequestDto request, CancellationToken ct)
    {
        try
        {
            Zone editedZone = await eventService.EditZoneAsync(
                eventId,
                zoneId,
                request.Name,
                request.Area.Select(point => point.ToDomain()),
                request.Capacity,
                ct);

            return Ok(editedZone.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ZoneNotFoundException exception)
        {
            return ZoneNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            ModelStateDictionary errors = new ModelStateDictionary();
            errors.AddModelError(exception.ParamName ?? string.Empty, MessageWithoutParameterName(exception));
            return ValidationProblem(errors);
        }
    }

    /// <summary>
    /// Deletes a zone with its history (ID-36). 204 without a body; 404 "Event not found" when the
    /// event does not exist, 404 "Zone not found" when the event has no zone with that ID.
    /// Ingestion-server is told through EventUpdated with the remaining zones.
    /// </summary>
    [HttpDelete("{eventId:guid}/zones/{zoneId:guid}")]
    public async Task<IActionResult> DeleteZone(Guid eventId, Guid zoneId, CancellationToken ct)
    {
        try
        {
            await eventService.DeleteZoneAsync(eventId, zoneId, ct);
            return NoContent();
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ZoneNotFoundException exception)
        {
            return ZoneNotFound(exception);
        }
    }

    // A 404 as ProblemDetails (application/problem+json), like the 400s, so the dashboard can
    // read every error the same way
    private ObjectResult EventNotFound(EventNotFoundException exception)
    {
        return Problem(statusCode: StatusCodes.Status404NotFound, title: "Event not found", detail: exception.Message);
    }

    // Like EventNotFound, with its own title, so the dashboard can tell a deleted event from a
    // deleted zone
    private ObjectResult ZoneNotFound(ZoneNotFoundException exception)
    {
        return Problem(statusCode: StatusCodes.Status404NotFound, title: "Zone not found", detail: exception.Message);
    }

    // ArgumentException.Message ends with " (Parameter 'endTime')" (and for
    // ArgumentOutOfRangeException also "Actual value was …"). The parameter is already the key
    // in "errors", so only the text before it is kept.
    private static string MessageWithoutParameterName(ArgumentException exception)
    {
        if (exception.ParamName == null)
        {
            return exception.Message;
        }

        int suffixStart = exception.Message.IndexOf($" (Parameter '{exception.ParamName}')", StringComparison.Ordinal);
        return suffixStart < 0 ? exception.Message : exception.Message[..suffixStart];
    }

    /// <summary>
    /// GET /events/active: the upcoming and running events, for ingestion-server's startup sync
    /// (ID-23); ingestion must know an event before it starts. Open without a token, since
    /// ingestion has none; it holds no personal data.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("active")]
    public async Task<ActionResult<List<EventDto>>> GetActiveEvents(CancellationToken ct)
    {
        IReadOnlyList<Event> activeEvents = await eventService.GetActiveAsync(ct);

        return Ok(activeEvents.Select(activeEvent => activeEvent.ToDto()).ToList());
    }
}
