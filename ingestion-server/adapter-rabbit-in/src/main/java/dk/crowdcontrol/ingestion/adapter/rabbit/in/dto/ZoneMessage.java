package dk.crowdcontrol.ingestion.adapter.rabbit.in.dto;

import java.util.List;
import java.util.UUID;

/**
 * A zone in EventCreated/EventUpdated. Must match Zone in contracts/schemas/shared/common.v1.json.
 *
 * @param zoneId the zone's ID from processing-server
 * @param name   the zone's name
 * @param area   the zone's corners in the order they were drawn (at least 3)
 */
public record ZoneMessage(UUID zoneId, String name, List<GeoPointMessage> area)
{
}
