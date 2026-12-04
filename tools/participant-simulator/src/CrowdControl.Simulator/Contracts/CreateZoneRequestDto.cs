namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// The body of POST /events/{eventId}/zones on processing-server. Written by hand against
/// contracts/schemas/rest/CreateZoneRequest.v1.json. Capacity is optional (ID-27).
/// </summary>
public record CreateZoneRequestDto(string Name, IReadOnlyList<GeoPointDto> Area, int? Capacity = null);
