package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.in.SyncActiveEventsUseCase;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventSource;
import dk.crowdcontrol.ingestion.domain.Event;

import java.util.List;
import java.util.Set;
import java.util.UUID;
import java.util.stream.Collectors;

/**
 * Copies the active events from processing-server into ActiveEventRepository, and removes stored
 * events that processing-server no longer has.
 * <p>
 * The removal is the fallback for EventDeleted (ID-35): if RabbitMQ was down when an event was
 * deleted, the message is lost, and the event would otherwise keep accepting positions until its
 * end time. Only events that were stored <em>before</em> the fetch are removed, so an event that
 * arrives through RabbitMQ while the sync runs is kept. Local events that processing-server does
 * not know (the demo event) are never removed.
 * <p>
 * Deliberately has no Spring annotations; it is wired in UseCaseConfig in bootstrap.
 */
public class SyncActiveEventsService implements SyncActiveEventsUseCase
{
  private final ActiveEventSource activeEventSource;
  private final ActiveEventRepository activeEventRepository;
  private final Set<UUID> localEventIds;

  /**
   * @param activeEventSource     where the active events are fetched from
   * @param activeEventRepository where the events are stored
   * @param localEventIds         events that only exist in ingestion-server (e.g. the demo event)
   *                              and are kept although processing-server does not return them
   */
  public SyncActiveEventsService(ActiveEventSource activeEventSource,
      ActiveEventRepository activeEventRepository, Set<UUID> localEventIds)
  {
    this.activeEventSource = activeEventSource;
    this.activeEventRepository = activeEventRepository;
    this.localEventIds = Set.copyOf(localEventIds);
  }

  /**
   * Without local events.
   *
   * @param activeEventSource     where the active events are fetched from
   * @param activeEventRepository where the events are stored
   */
  public SyncActiveEventsService(ActiveEventSource activeEventSource,
      ActiveEventRepository activeEventRepository)
  {
    this(activeEventSource, activeEventRepository, Set.of());
  }

  @Override public int sync()
  {
    // Read before the fetch. If the fetch fails, it throws, and nothing is removed.
    Set<UUID> storedBefore = activeEventRepository.findAllIds();

    List<Event> activeEvents = activeEventSource.fetchActiveEvents();

    for (Event event : activeEvents)
    {
      activeEventRepository.createOrReplace(event);
    }

    Set<UUID> activeIds = activeEvents.stream().map(Event::getId).collect(Collectors.toSet());
    for (UUID storedId : storedBefore)
    {
      if (!activeIds.contains(storedId) && !localEventIds.contains(storedId))
      {
        activeEventRepository.delete(storedId);
      }
    }
    return activeEvents.size();
  }
}
