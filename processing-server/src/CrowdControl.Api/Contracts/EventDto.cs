namespace CrowdControl.Api.Contracts;

/// <summary>
/// An event as the Api returns it. Matches Event in contracts/schemas/shared/common.v1.json; the times are
/// UTC.
/// </summary>
public class EventDto
{
    /// <summary>The event's ID.</summary>
    public required Guid EventId { get; init; }
    /// <summary>The event's name.</summary>
    public required string Name { get; init; }
    /// <summary>When the event starts.</summary>
    public required DateTime StartTime { get; init; }
    /// <summary>When the event ends.</summary>
    public required DateTime EndTime { get; init; }
    /// <summary>How often the mobile app sends its position, in seconds.</summary>
    public required int SendIntervalSeconds { get; init; }
    /// <summary>The event's area as a polygon.</summary>
    public required List<GeoPointDto> Area { get; init; }
    /// <summary>The event's zones.</summary>
    public required List<ZoneDto> Zones { get; init; }
}