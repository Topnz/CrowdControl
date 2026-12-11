using CrowdControl.Api.Contracts;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.ViewHistory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CrowdControl.Api.Controllers;

/// <summary>
/// An event's stored counts for the dashboard's History page (ID-37), after
/// contracts/openapi/processing-api.yaml: the moments in a range and the highest counts in a range.
/// <c>from</c> is included and <c>to</c> is not. 400 (keyed by from or to) when either is missing,
/// is not a date and time, or to is not after from; 404 when the event does not exist.
/// </summary>
[ApiController]
[Route("events/{eventId:guid}/history")]
public class HistoryController(HistoryService historyService) : ControllerBase
{
    /// <summary>GET /events/{eventId}/history: the moments stored in the range, oldest first.</summary>
    [HttpGet]
    public async Task<ActionResult<EventHistoryDto>> GetHistory(Guid eventId, [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken ct)
    {
        if (MissingRange(from, to) is ActionResult missing)
        {
            return missing;
        }

        try
        {
            EventHistory history = await historyService.GetHistoryAsync(eventId, from!.Value.UtcDateTime, to!.Value.UtcDateTime, ct);
            return Ok(history.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            return InvalidRange(exception);
        }
    }

    /// <summary>
    /// GET /events/{eventId}/history/peaks: the highest counts in the range and when they were first
    /// reached.
    /// </summary>
    [HttpGet("peaks")]
    public async Task<ActionResult<HistoryPeaksDto>> GetPeaks(Guid eventId, [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken ct)
    {
        if (MissingRange(from, to) is ActionResult missing)
        {
            return missing;
        }

        try
        {
            HistoryPeaks peaks = await historyService.GetPeaksAsync(eventId, from!.Value.UtcDateTime, to!.Value.UtcDateTime, ct);
            return Ok(peaks.ToDto());
        }
        catch (EventNotFoundException exception)
        {
            return EventNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            return InvalidRange(exception);
        }
    }

    // A value that is not a date and time never gets here: [ApiController] answers 400 keyed by
    // the parameter first
    private ActionResult? MissingRange(DateTimeOffset? from, DateTimeOffset? to)
    {
        ModelStateDictionary errors = new ModelStateDictionary();
        if (from == null)
        {
            errors.AddModelError("from", "The start of the range is required.");
        }
        if (to == null)
        {
            errors.AddModelError("to", "The end of the range is required.");
        }
        return errors.IsValid ? null : ValidationProblem(errors);
    }

    private ActionResult InvalidRange(ArgumentException exception)
    {
        ModelStateDictionary errors = new ModelStateDictionary();
        string message = exception.Message;
        int suffixStart = message.IndexOf($" (Parameter '{exception.ParamName}')", StringComparison.Ordinal);
        errors.AddModelError(exception.ParamName ?? string.Empty, suffixStart < 0 ? message : message[..suffixStart]);
        return ValidationProblem(errors);
    }

    private ObjectResult EventNotFound(EventNotFoundException exception)
    {
        return Problem(statusCode: StatusCodes.Status404NotFound, title: "Event not found", detail: exception.Message);
    }
}
