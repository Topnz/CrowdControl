namespace CrowdControl.Api.Contracts;

/// <summary>A zone as the Api returns it. Matches Zone in contracts/schemas/shared/common.v1.json.</summary>
public class ZoneDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; set; }
    /// <summary>The zone's name.</summary>
    public required string Name { get; set; }
    /// <summary>The zone's area as a polygon.</summary>
    public required List<GeoPointDto> Area { get; set; }

    // Null when the zone has no capacity (sent as JSON null, ID-27)
    /// <summary>The zone's capacity; null when it has none (ID-27).</summary>
    public int? Capacity { get; set; }
}