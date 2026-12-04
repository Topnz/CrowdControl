using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

/// <summary>
/// The body of POST /events/{eventId}/zones (ID-25). Matches
/// contracts/schemas/rest/CreateZoneRequest.v1.json. The attributes give a 400 that names the
/// exact field before the request reaches the domain; the rules that need the event (inside the
/// event's area, a unique name) are checked by Event.AddZone.
/// </summary>
public class CreateZoneRequestDto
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
