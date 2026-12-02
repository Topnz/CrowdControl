package dk.crowdcontrol.ingestion.adapter.rabbit.in.dto;

import java.util.UUID;

/**
 * The body of EventDeleted on the event-changes exchange. Must match
 * contracts/schemas/rabbitMQ/EventDeleted.v1.json.
 *
 * @param eventId the ID of the deleted event
 */
public record EventDeletedMessage(UUID eventId)
{
}
