namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// The body of POST /events on processing-server. Written by hand against
/// contracts/schemas/rest/CreateEventRequest.v1.json; the simulator creates its festival with it.
/// </summary>
public record CreateEventRequestDto(
    string Name,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int SendIntervalSeconds,
    IReadOnlyList<GeoPointDto> Area);
