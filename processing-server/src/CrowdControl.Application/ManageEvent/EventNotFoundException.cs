namespace CrowdControl.Application.ManageEvent;

/// <summary>
/// Thrown by EventService when no event has the given ID. The Api turns it into a 404, as
/// opposed to ArgumentException, which means invalid input and becomes a 400.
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
