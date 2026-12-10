package dk.crowdcontrol.ingestion.startup;

import dk.crowdcontrol.ingestion.application.port.in.DeleteEndedEventsUseCase;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.dao.DataAccessException;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;

/**
 * Deletes ended events from event-db at startup and then at a fixed interval
 * (crowdcontrol.cleanup.interval), so ingestion-server does not keep events it has no use for (ID-39).
 * <p>
 * If event-db cannot be reached, a warning is logged and the next run tries again, so
 * ingestion-server keeps running. Other errors are bugs and are logged by the scheduler.
 */
@Component
class EndedEventCleaner
{
  private static final Logger log = LoggerFactory.getLogger(EndedEventCleaner.class);

  private final DeleteEndedEventsUseCase deleteEndedEventsUseCase;

  /** @param deleteEndedEventsUseCase deletes the events whose end time has passed */
  EndedEventCleaner(DeleteEndedEventsUseCase deleteEndedEventsUseCase)
  {
    this.deleteEndedEventsUseCase = deleteEndedEventsUseCase;
  }

  /** Runs the delete and logs how many events were deleted, if any. */
  @Scheduled(initialDelay = 0, fixedDelayString = "${crowdcontrol.cleanup.interval}")
  void deleteEndedEvents()
  {
    try
    {
      int deleted = deleteEndedEventsUseCase.deleteEndedEvents();
      if (deleted > 0)
        log.info("Deleted {} ended events from event-db", deleted);
    }
    catch (DataAccessException e)
    {
      log.warn("Could not delete ended events from event-db, trying again later: {}",
          e.getMostSpecificCause().getMessage());
    }
  }
}
