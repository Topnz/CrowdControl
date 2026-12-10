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
    /// <summary>The zone's new name, unique within the event ignoring case.</summary>
    [Required]
    public required string Name { get; set; }

    /// <summary>The zone's area as a polygon of at least 3 corners, inside the event's area.</summary>
    [Required, MinLength(3)]
    public required List<GeoPointDto> Area { get; set; }

    // Optional (ID-27): null or left out means the zone has no capacity
    /// <summary>The zone's capacity (ID-27); null removes it.</summary>
    [Range(1, int.MaxValue)]
    public int? Capacity { get; set; }
}
