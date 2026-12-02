package dk.crowdcontrol.ingestion.application.port.in;

/**
 * In-port: remove the events that have ended, with their zones, so ingestion-server does not
 * keep data it has no use for (ID-39). Called by EndedEventCleaner at startup and at a fixed
 * interval, and implemented by DeleteEndedEventsService.
 */
public interface DeleteEndedEventsUseCase
{
  /**
   * Removes every event whose end time is before the current time.
   *
   * @return the number of events removed in this call
   */
  int deleteEndedEvents();
}
