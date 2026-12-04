namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of POST /events/{eventId}/zones (ID-25). Written by hand against
/// contracts/schemas/rest/CreateZoneRequest.v1.json. The Api decides whether the zone lies
/// inside the event's area and whether the name is free.
/// </summary>
public class CreateZoneRequestDto
{
    public required string Name { get; set; }
    public required List<GeoPointDto> Area { get; set; }

    /// <summary>Optional maximum number of participants, at least 1 (ID-27); null for none.</summary>
    public int? Capacity { get; set; }
}
