package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertTrue;

/** Tests {@link ApplyEventChangeService}: created/updated events are stored, deleted ones removed. */
class ApplyEventChangeServiceTest
{
  private static final Instant START = Instant.parse("2026-07-01T10:00:00Z");

  private final FakeActiveEventRepository repository = new FakeActiveEventRepository();
  private final ApplyEventChangeService service = new ApplyEventChangeService(repository);

  @Test
  void eventCreatedOrUpdated_newEvent_isStored()
  {
    Event event = event(UUID.randomUUID(), "Roskilde");

    service.eventCreatedOrUpdated(event);

    assertSame(event, repository.events.get(event.getId()));
  }

  @Test
  void eventCreatedOrUpdated_knownEvent_isReplaced()
  {
    UUID id = UUID.randomUUID();
    service.eventCreatedOrUpdated(event(id, "Old"));

    service.eventCreatedOrUpdated(event(id, "New"));

    assertEquals(1, repository.events.size());
    assertEquals("New", repository.events.get(id).getName());
  }

  @Test
  void eventDeleted_knownEvent_isRemoved()
  {
    Event event = event(UUID.randomUUID(), "Roskilde");
    service.eventCreatedOrUpdated(event);

    service.eventDeleted(event.getId());

    assertFalse(repository.events.containsKey(event.getId()));
  }

  @Test
  void eventDeleted_unknownEvent_doesNothing()
  {
    service.eventDeleted(UUID.randomUUID());

    assertTrue(repository.events.isEmpty());
  }

  private static Event event(UUID id, String name)
  {
    Boundary area = new Boundary(List.of(
        new GeoPoint(55.0, 12.0), new GeoPoint(55.0, 12.1), new GeoPoint(55.1, 12.1)));
    return new Event(id, name, START, START.plus(Duration.ofHours(12)), Duration.ofSeconds(10), area, List.of());
  }

  /** Events in a HashMap, which the test can inspect directly. */
  private static class FakeActiveEventRepository implements ActiveEventRepository
  {
    final Map<UUID, Event> events = new HashMap<>();

    @Override public Optional<Event> findById(UUID eventId)
    {
      return Optional.ofNullable(events.get(eventId));
    }

    @Override public Set<UUID> findAllIds()
    {
      return Set.copyOf(events.keySet());
    }

    @Override public void createOrReplace(Event event)
    {
      events.put(event.getId(), event);
    }

    @Override public void delete(UUID eventId)
    {
      events.remove(eventId);
    }

    @Override public int deleteEndedBefore(Instant time)
    {
      throw new UnsupportedOperationException("not used by this test");
    }
  }
}
