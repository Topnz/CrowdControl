using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of PUT /events/{eventId} (ID-33). Written by hand against
/// contracts/schemas/rest/EditEventRequest.v1.json.
/// </summary>
public class EditEventRequestDto
{
    // No Id: the event is identified by the ID in the path (PUT /events/{eventId})
    // [Required] on a string also rejects "" and whitespace, so no [MinLength(1)] is needed
    /// <summary>The event's name.</summary>
    [Required]
    public required string Name { get; set; }
    // DateTimeOffset instead of DateTime, so the offset the client sends ("Z" or "+01:00") is kept
    // and .UtcDateTime converts it to UTC. The contract's date-time format requires an offset;
    // System.Text.Json still accepts a time without one and then assumes the server's offset.
    /// <summary>When the event starts.</summary>
    public required DateTimeOffset StartTime { get; set; }
    /// <summary>When the event ends; in the future and after the start.</summary>
    public required DateTimeOffset EndTime { get; set; }
    // Same rule as "minimum": 1 in the contract and as the domain's check, but with the key
    // "SendIntervalSeconds" in the 400 instead of the domain's parameter name
    /// <summary>How often the mobile app sends its position, in seconds.</summary>
    [Range(1, int.MaxValue)]
    public required int SendIntervalSeconds { get; set; }
    /// <summary>The event's area; every zone must still lie inside it.</summary>
    [Required, MinLength(3)] 
    public required List<GeoPointDto> Area { get; set; }
}