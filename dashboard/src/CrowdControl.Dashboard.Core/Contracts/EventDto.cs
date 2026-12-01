namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// An event with its area and zones, as the Api returns it (GET /events/{eventId}). Written by
/// hand against Event in contracts/schemas/shared/common.v1.json. The times are UTC.
/// </summary>
public class EventDto
{
    public required Guid EventId { get; init; }
    public required string Name { get; init; }
    public required DateTime StartTime { get; init; }
    public required DateTime EndTime { get; init; }
    public required int SendIntervalSeconds { get; init; }
    public required List<GeoPointDto> Area { get; init; }
    public required List<ZoneDto> Zones { get; init; }
}
