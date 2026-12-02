package dk.crowdcontrol.ingestion.application.port.in;

import java.util.UUID;

/**
 * Thrown when the mobile app asks for an event that ingestion-server does not know,
 * or that has ended. The REST adapter responds with HTTP 404.
 */
public class EventNotFoundException extends RuntimeException
{
  /** @param eventId the ID the mobile app asked for; included in the response */
  public EventNotFoundException(UUID eventId)
  {
    super("Event " + eventId + " findes ikke eller er afsluttet");
  }
}
