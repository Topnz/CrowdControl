namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// The body of POST /positions on ingestion-server, the same as mobile-app/app.js sends. Written
/// by hand against PositionRequest in contracts/openapi/ingestion-api.yaml: sessionId is a UUID
/// (anything else gives 400), accuracy is in metres and timestamp is when the position was measured.
/// </summary>
public record PositionRequestDto(
    Guid SessionId,
    Guid EventId,
    double Latitude,
    double Longitude,
    double Accuracy,
    DateTimeOffset Timestamp);
