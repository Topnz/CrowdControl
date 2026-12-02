package dk.crowdcontrol.ingestion.application.port.in;

import dk.crowdcontrol.ingestion.domain.Event;

import java.util.UUID;

/**
 * In-port: apply an event change from processing-server (EventCreated, EventUpdated or
 * EventDeleted on the event-changes exchange), so positions for a new or changed event are
 * accepted without a restart (ID-23). Called by EventChangeListener and implemented by
 * ApplyEventChangeService.
 */
public interface ApplyEventChangeUseCase
{
  /**
   * Stores the event, or replaces the stored copy with its area and zones (EventCreated/EventUpdated
   * carry the whole event).
   *
   * @param event the event as processing-server sent it
   */
  void eventCreatedOrUpdated(Event event);

  /**
   * Removes the event and its zones (EventDeleted). Does nothing if it is not known.
   *
   * @param eventId the ID of the deleted event
   */
  void eventDeleted(UUID eventId);
}
