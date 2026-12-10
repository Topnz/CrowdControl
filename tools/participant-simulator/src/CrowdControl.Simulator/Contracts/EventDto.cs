namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// An event with its area and zones, as processing-server returns it (201 from POST /events and
/// GET /events/{eventId}). Written by hand against Event in contracts/schemas/shared/common.v1.json.
/// </summary>
public record EventDto(
    Guid EventId,
    string Name,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int SendIntervalSeconds,
    IReadOnlyList<GeoPointDto> Area,
    IReadOnlyList<ZoneDto> Zones);

/// <summary>
/// A zone of an event. Matches Zone in contracts/schemas/shared/common.v1.json; capacity is null
/// when the zone has none (ID-27).
/// </summary>
public record ZoneDto(Guid ZoneId, string Name, IReadOnlyList<GeoPointDto> Area, int? Capacity = null);
