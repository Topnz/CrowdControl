package dk.crowdcontrol.ingestion.adapter.rabbit.in.dto;

import java.time.Instant;
import java.util.List;
import java.util.UUID;

/**
 * The body of EventCreated and EventUpdated on the event-changes exchange (processing-server ->
 * ingestion-server, ID-23). The field names are the JSON keys and must match Event in
 * contracts/schemas/shared/common.v1.json. A copy of EventDto in adapter-processing-client on
 * purpose, since adapters do not depend on each other; contracts/ keeps them the same.
 *
 * @param eventId             the event's ID from processing-server
 * @param name                the event's name
 * @param startTime           start time; sent as ISO 8601 text in UTC
 * @param endTime             end time; sent as ISO 8601 text in UTC
 * @param sendIntervalSeconds how often the mobile app should send the position, in seconds;
 *                            an Integer, so a missing field is caught instead of becoming 0
 * @param area                the event's corners in the order they were drawn (at least 3)
 * @param zones               the event's zones; empty if it has none
 */
public record EventMessage(
    UUID eventId,
    String name,
    Instant startTime,
    Instant endTime,
    Integer sendIntervalSeconds,
    List<GeoPointMessage> area,
    List<ZoneMessage> zones)
{
}
