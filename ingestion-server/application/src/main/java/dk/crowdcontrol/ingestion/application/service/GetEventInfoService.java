package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.in.EventNotFoundException;
import dk.crowdcontrol.ingestion.application.port.in.GetEventInfoUseCase;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Event;

import java.time.Clock;
import java.util.UUID;

/**
 * Looks up an event for the mobile app. Upcoming and running events are returned;
 * an unknown or ended event gives EventNotFoundException, as ingestion-api.yaml promises.
 * <p>
 * Deliberately has no Spring annotations; it is wired in UseCaseConfig in bootstrap.
 */
public class GetEventInfoService implements GetEventInfoUseCase
{
  private final ActiveEventRepository activeEventRepository;
  private final Clock clock;

  /**
   * @param activeEventRepository the events ingestion-server knows
   * @param clock                 the clock that decides whether an event has ended; a fixed clock in tests
   */
  public GetEventInfoService(ActiveEventRepository activeEventRepository, Clock clock)
  {
    this.activeEventRepository = activeEventRepository;
    this.clock = clock;
  }

  @Override public Event getEventInfo(UUID eventId)
  {
    Event event = activeEventRepository.findById(eventId)
        .orElseThrow(() -> new EventNotFoundException(eventId));

    // The end time is exclusive, as in Event.isActiveAt: at the end time the event has ended
    if (!clock.instant().isBefore(event.getEndTime()))
      throw new EventNotFoundException(eventId);

    return event;
  }
}
