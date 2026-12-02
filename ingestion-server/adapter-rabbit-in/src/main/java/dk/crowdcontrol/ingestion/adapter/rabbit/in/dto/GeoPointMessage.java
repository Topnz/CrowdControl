package dk.crowdcontrol.ingestion.adapter.rabbit.in.dto;

/**
 * A corner of an area in EventCreated/EventUpdated. Must match GeoPoint in
 * contracts/schemas/shared/common.v1.json. Doubles, so a missing coordinate is caught.
 *
 * @param latitude  latitude in degrees (WGS84)
 * @param longitude longitude in degrees (WGS84)
 */
public record GeoPointMessage(Double latitude, Double longitude)
{
}
