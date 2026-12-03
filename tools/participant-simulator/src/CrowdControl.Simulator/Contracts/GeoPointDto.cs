namespace CrowdControl.Simulator.Contracts;

/// <summary>
/// A point in WGS84. Matches GeoPoint in contracts/schemas/shared/common.v1.json.
/// </summary>
public record GeoPointDto(double Latitude, double Longitude);
