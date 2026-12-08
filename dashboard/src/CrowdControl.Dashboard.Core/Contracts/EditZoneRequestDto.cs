namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of PUT /events/{eventId}/zones/{zoneId} (ID-34). Written by hand against
/// contracts/schemas/rest/EditZoneRequest.v1.json.
/// </summary>
public class EditZoneRequestDto
{
    public required string Name { get; set; }
    public required List<GeoPointDto> Area { get; set; }

    /// <summary>Optional maximum number of participants, at least 1 (ID-27); null for none.</summary>
    public int? Capacity { get; set; }
}
