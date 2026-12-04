namespace CrowdControl.Api.Contracts;

public class ZoneDto
{
    public required Guid ZoneId { get; set; }
    public required string Name { get; set; }
    public required List<GeoPointDto> Area { get; set; }

    // Null when the zone has no capacity (sent as JSON null, ID-27)
    public int? Capacity { get; set; }
}