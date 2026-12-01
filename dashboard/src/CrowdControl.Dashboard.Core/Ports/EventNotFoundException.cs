namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// Thrown by an adapter of an event port when the Api answers 404 for an event (ProblemDetails
/// with title "Event not found"), e.g. GET /events/{eventId} or POST /events/{eventId}/zones.
/// A page catches it and navigates to /events/not-found (Pages/EventNotFound.razor).
/// Not used yet: the first port that fetches an event comes in step 5 of ID-25.
/// </summary>
public class EventNotFoundException : Exception
{
    public Guid EventId { get; }

    public EventNotFoundException(Guid eventId)
        : base($"Event {eventId} does not exist")
    {
        EventId = eventId;
    }
}
