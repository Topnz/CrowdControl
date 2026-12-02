package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.in.DeleteEndedEventsUseCase;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;

import java.time.Clock;
import java.util.Objects;

/**
 * Removes ended events from ActiveEventRepository (ID-39). There is no grace period: an ended
 * event already rejects every position ({@code Event.isActiveAt}), so it is useless here.
 * Deliberately has no Spring annotations; it is wired in UseCaseConfig in bootstrap.
 */
public class DeleteEndedEventsService implements DeleteEndedEventsUseCase
{
  private final ActiveEventRepository activeEventRepository;
  private final Clock clock;

  /**
   * @param activeEventRepository where the events are removed from
   * @param clock                 gives the current time; a fixed clock in tests
   */
  public DeleteEndedEventsService(ActiveEventRepository activeEventRepository, Clock clock)
  {
    this.activeEventRepository = Objects.requireNonNull(activeEventRepository, "activeEventRepository");
    this.clock = Objects.requireNonNull(clock, "clock");
  }

  @Override public int deleteEndedEvents()
  {
    return activeEventRepository.deleteEndedBefore(clock.instant());
  }
}
