namespace CrowdControl.Application;

/// <summary>
/// A position that ingestion-server has accepted for an active event.
/// Matches contracts/schemas/rabbitMQ/PositionReceived.v1.json.
/// ZoneIds is empty if the position is inside the event but outside all zones. It is not used:
/// processing-server decides the zones itself with Boundary.Contains (ID-25, decision 9), and
/// the field is removed in PositionReceived.v2.
/// </summary>
public record PositionReceived(
    Guid SessionId,
    Guid EventId,
    IReadOnlyList<Guid> ZoneIds,
    double Latitude,
    double Longitude,
    double Accuracy,
    DateTimeOffset Timestamp);
