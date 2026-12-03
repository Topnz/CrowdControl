package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.in.EventNotFoundException;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import org.junit.jupiter.api.Test;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;

/**
 * Tests {@link GetEventInfoService}: upcoming and running events are returned (ID-29),
 * unknown and ended events give EventNotFoundException.
 */
class GetEventInfoServiceTest
{
  private static final Instant START = Instant.parse("2026-07-01T10:00:00Z");
  private static final Instant END = Instant.parse("2026-07-01T22:00:00Z");

  private final Event event = new Event(UUID.randomUUID(), "Festival", START, END,
      Duration.ofSeconds(30), square(), List.of());

  private final FakeActiveEventRepository repository = new FakeActiveEventRepository();

  @Test
  void runningEventIsReturned()
  {
    repository.createOrReplace(event);

    assertSame(event, serviceAt(START.plusSeconds(60)).getEventInfo(event.getId()));
  }

  @Test
  void upcomingEventIsReturned()
  {
    repository.createOrReplace(event);

    assertSame(event, serviceAt(START.minusSeconds(3600)).getEventInfo(event.getId()));
  }

  @Test
  void unknownEventIsNotFound()
  {
    assertThrows(EventNotFoundException.class,
        () -> serviceAt(START).getEventInfo(UUID.randomUUID()));
  }

  @Test
  void eventIsNotFoundAtItsEndTime()
  {
    repository.createOrReplace(event);

    assertThrows(EventNotFoundException.class,
        () -> serviceAt(END).getEventInfo(event.getId()));
  }

  @Test
  void endedEventIsNotFound()
  {
    repository.createOrReplace(event);

    assertThrows(EventNotFoundException.class,
        () -> serviceAt(END.plusSeconds(1)).getEventInfo(event.getId()));
  }

  /** The service with a clock that stands still at the given time. */
  private GetEventInfoService serviceAt(Instant now)
  {
    return new GetEventInfoService(repository, Clock.fixed(now, ZoneOffset.UTC));
  }

  /** A square of 1 x 1 degree with its south-west corner at (0, 0). */
  private static Boundary square()
  {
    return new Boundary(List.of(
        new GeoPoint(0, 0),
        new GeoPoint(0, 1),
        new GeoPoint(1, 1),
        new GeoPoint(1, 0)));
  }

  /** Events in a HashMap, so the service can be tested without Spring. */
  private static class FakeActiveEventRepository implements ActiveEventRepository
  {
    private final Map<UUID, Event> events = new HashMap<>();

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
