namespace CrowdControl.Application.ManageEvent;

/// <summary>
/// Thrown by EventService when the event exists but has no zone with the given ID (ID-36), also
/// when the zone belongs to another event. The Api turns it into a 404 with the title
/// "Zone not found", next to EventNotFoundException's "Event not found".
/// </summary>
public class ZoneNotFoundException : Exception
{
    public Guid EventId { get; }

    public Guid ZoneId { get; }

    public ZoneNotFoundException(Guid eventId, Guid zoneId)
        : base($"Event {eventId} has no zone {zoneId}")
    {
        EventId = eventId;
        ZoneId = zoneId;
    }
}
