namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// A zone in an event, as the Api returns it (201 from POST /events/{eventId}/zones, and in
/// EventDto.Zones). Written by hand against Zone in contracts/schemas/shared/common.v1.json.
/// </summary>
public class ZoneDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; init; }
    /// <summary>The zone's name.</summary>
    public required string Name { get; init; }
    /// <summary>The zone's area.</summary>
    public required List<GeoPointDto> Area { get; init; }

    /// <summary>The maximum number of participants, or null when the zone has none (ID-27).</summary>
    public int? Capacity { get; init; }
}
