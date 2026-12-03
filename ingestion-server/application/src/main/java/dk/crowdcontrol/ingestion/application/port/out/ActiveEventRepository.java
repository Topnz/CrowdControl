package dk.crowdcontrol.ingestion.application.port.out;

import dk.crowdcontrol.ingestion.domain.Event;

import java.time.Instant;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;

/**
 * Out-port: the active events known to ingestion-server, so positions can be checked
 * against the event's area and time span. To be populated from processing-server (REST at
 * startup and EventCreated/EventUpdated/EventDeleted on RabbitMQ).
 */
public interface ActiveEventRepository
{
  /**
   * @param eventId the event's ID
   * @return the event, or empty if it is not known
   */
  Optional<Event> findById(UUID eventId);

  /**
   * The IDs of every stored event, used by the startup sync to find events that processing-server
   * no longer has (e.g. deleted while RabbitMQ was down, ID-35).
   *
   * @return the IDs, in no particular order; empty if no events are stored
   */
  Set<UUID> findAllIds();

  /**
   * Stores the event, or replaces it if one with the same ID already exists
   * (EventCreated/EventUpdated).
   *
   * @param event the event to store
   */
  void createOrReplace(Event event);

  /**
   * Removes the event (EventDeleted). Does nothing if it does not exist.
   *
   * @param eventId the ID of the event to remove
   */
  void delete(UUID eventId);

  /**
   * Removes every event, with its zones, whose end time is before the given time (ID-39).
   * An ended event no longer accepts positions, so ingestion-server has no use for it.
   * An event whose end time equals {@code time} is kept.
   *
   * @param time the cut-off; usually the current time
   * @return the number of events removed
   */
  int deleteEndedBefore(Instant time);
}
