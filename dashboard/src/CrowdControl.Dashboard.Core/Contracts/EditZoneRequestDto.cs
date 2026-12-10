namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of PUT /events/{eventId}/zones/{zoneId} (ID-34). Written by hand against
/// contracts/schemas/rest/EditZoneRequest.v1.json.
/// </summary>
public class EditZoneRequestDto
{
    /// <summary>The zone's name; unique within the event, ignoring case.</summary>
    public required string Name { get; set; }
    /// <summary>The zone's area, inside the event's area.</summary>
    public required List<GeoPointDto> Area { get; set; }

    /// <summary>Optional maximum number of participants, at least 1 (ID-27); null for none.</summary>
    public int? Capacity { get; set; }
}
