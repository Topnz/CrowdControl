namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// A zone in an event, as the Api returns it (201 from POST /events/{eventId}/zones, and in
/// EventDto.Zones). Written by hand against Zone in contracts/schemas/shared/common.v1.json.
/// Capacity is not part of the contract (ID-27).
/// </summary>
public class ZoneDto
{
    public required Guid ZoneId { get; init; }
    public required string Name { get; init; }
    public required List<GeoPointDto> Area { get; init; }
}
