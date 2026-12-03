package dk.crowdcontrol.ingestion.adapter.inmemory;

import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Event;
import org.springframework.context.annotation.Profile;
import org.springframework.stereotype.Component;

import java.time.Instant;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Keeps active events in memory with the "offline" profile, which runs without event-db.
 * The other profiles use JdbcActiveEventRepository (event-db).
 * ConcurrentHashMap, because requests are handled on several threads at once.
 */
@Component
@Profile("offline")
public class InMemoryActiveEventRepository implements ActiveEventRepository
{
  private final Map<UUID, Event> activeEvents = new ConcurrentHashMap<>();

  @Override public Optional<Event> findById(UUID eventId)
  {
    return Optional.ofNullable(activeEvents.get(eventId));
  }

  @Override public Set<UUID> findAllIds()
  {
    return Set.copyOf(activeEvents.keySet());
  }

  @Override public void createOrReplace(Event event)
  {
    activeEvents.put(event.getId(), event);
  }

  @Override public void delete(UUID eventId)
  {
    activeEvents.remove(eventId);
  }

  @Override public int deleteEndedBefore(Instant time)
  {
    int before = activeEvents.size();
    activeEvents.values().removeIf(event -> event.getEndTime().isBefore(time));
    return before - activeEvents.size();
  }
}
