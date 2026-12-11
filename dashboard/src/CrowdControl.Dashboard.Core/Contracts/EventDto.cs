namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// An event with its area and zones, as the Api returns it (GET /events/{eventId}). Written by
/// hand against Event in contracts/schemas/shared/common.v1.json. The times are UTC.
/// </summary>
public class EventDto
{
    /// <summary>The event's ID.</summary>
    public required Guid EventId { get; init; }
    /// <summary>The event's name.</summary>
    public required string Name { get; init; }
    /// <summary>When the event starts (UTC).</summary>
    public required DateTime StartTime { get; init; }
    /// <summary>When the event ends (UTC).</summary>
    public required DateTime EndTime { get; init; }
    /// <summary>How often the mobile app sends its position, in seconds.</summary>
    public required int SendIntervalSeconds { get; init; }
    /// <summary>The event's area.</summary>
    public required List<GeoPointDto> Area { get; init; }
    /// <summary>The event's zones.</summary>
    public required List<ZoneDto> Zones { get; init; }
}
