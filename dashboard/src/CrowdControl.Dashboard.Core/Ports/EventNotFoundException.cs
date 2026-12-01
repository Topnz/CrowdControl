namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// Thrown by an adapter of an event port when the Api answers 404 for an event (ProblemDetails
/// with title "Event not found"), e.g. GET /events/{eventId} or POST /events/{eventId}/zones.
/// A page catches it and navigates to /events/not-found (Pages/EventNotFound.razor).
/// Thrown by the adapters of <see cref="IEventsApi"/>; no page catches it yet (step 5b/5c of ID-25).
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
