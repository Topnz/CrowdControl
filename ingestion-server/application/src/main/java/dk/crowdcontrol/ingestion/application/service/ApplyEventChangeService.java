package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.in.ApplyEventChangeUseCase;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Event;

import java.util.Objects;
import java.util.UUID;

/**
 * Applies event changes from processing-server to ActiveEventRepository (ID-23). An ended event is
 * stored like any other; EndedEventCleaner removes it (ID-39).
 * Deliberately has no Spring annotations; it is wired in UseCaseConfig in bootstrap.
 */
public class ApplyEventChangeService implements ApplyEventChangeUseCase
{
  private final ActiveEventRepository activeEventRepository;

  /** @param activeEventRepository where the events are stored */
  public ApplyEventChangeService(ActiveEventRepository activeEventRepository)
  {
    this.activeEventRepository = Objects.requireNonNull(activeEventRepository, "activeEventRepository");
  }

  @Override public void eventCreatedOrUpdated(Event event)
  {
    activeEventRepository.createOrReplace(Objects.requireNonNull(event, "event"));
  }

  @Override public void eventDeleted(UUID eventId)
  {
    activeEventRepository.delete(Objects.requireNonNull(eventId, "eventId"));
  }
}
