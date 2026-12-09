using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

/// <summary>
/// The body of PUT /events/{eventId}/zones/{zoneId} (ID-34). Matches
/// contracts/schemas/rest/EditZoneRequest.v1.json; the rules that need the event are checked by
/// Event.EditZone.
/// </summary>
public class EditZoneRequestDto
{
    // [Required] on a string also rejects "" and whitespace, so no [MinLength(1)] is needed
    [Required]
    public required string Name { get; set; }

    [Required, MinLength(3)]
    public required List<GeoPointDto> Area { get; set; }

    // Optional (ID-27): null or left out means the zone has no capacity
    [Range(1, int.MaxValue)]
    public int? Capacity { get; set; }
}
