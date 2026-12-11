namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// Thrown by an adapter of <see cref="IEventsApi"/> when the Api answers 404 for a zone
/// (ProblemDetails with title "Zone not found"), e.g. DELETE /events/{eventId}/zones/{zoneId}
/// for a zone that is already deleted. The event itself exists; a missing event gives
/// <see cref="EventNotFoundException"/> instead.
/// </summary>
public class ZoneNotFoundException : Exception
{
    /// <summary>The event that was searched.</summary>
    public Guid EventId { get; }
    /// <summary>The ID the event has no zone with.</summary>
    public Guid ZoneId { get; }

    /// <summary>Creates the exception for the given event and zone IDs.</summary>
    public ZoneNotFoundException(Guid eventId, Guid zoneId)
        : base($"Zone {zoneId} does not exist in event {eventId}")
    {
        EventId = eventId;
        ZoneId = zoneId;
    }
}
