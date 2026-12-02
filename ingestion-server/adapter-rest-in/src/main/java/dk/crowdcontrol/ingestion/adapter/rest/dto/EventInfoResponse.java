package dk.crowdcontrol.ingestion.adapter.rest.dto;

import dk.crowdcontrol.ingestion.domain.Event;

import java.time.Instant;
import java.util.UUID;

/**
 * JSON body of the 200 response from GET /events/{eventId}.
 * See EventInfo in contracts/openapi/ingestion-api.yaml (additionalProperties: false, so only these fields).
 *
 * @param eventId             the event's ID
 * @param name                the event's name
 * @param startTime           when the event starts
 * @param endTime             when the event ends; the mobile app stops sending then (ID-21)
 * @param sendIntervalSeconds how often the mobile app sends the position, in seconds (ID-29)
 */
public record EventInfoResponse(
    UUID eventId,
    String name,
    Instant startTime,
    Instant endTime,
    long sendIntervalSeconds)
{
  /**
   * @param event the domain event
   * @return the event's settings for the mobile app
   */
  public static EventInfoResponse from(Event event)
  {
    return new EventInfoResponse(
        event.getId(),
        event.getName(),
        event.getStartTime(),
        event.getEndTime(),
        event.getSendInterval().toSeconds());
  }
}
