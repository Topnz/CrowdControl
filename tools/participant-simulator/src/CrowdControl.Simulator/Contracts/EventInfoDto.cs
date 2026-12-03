namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// The answer to GET /events/{eventId} on ingestion-server: what the mobile app needs to start
/// sharing (ID-29, ID-21). Written by hand against EventInfo in
/// contracts/openapi/ingestion-api.yaml. The times are strings, since Java sends up to nine
/// decimals and DateTimeOffset only reads seven; <see cref="IngestionTime.Parse"/> reads them.
/// </summary>
public record EventInfoDto(
    Guid EventId,
    string Name,
    string StartTime,
    string EndTime,
    int SendIntervalSeconds);
