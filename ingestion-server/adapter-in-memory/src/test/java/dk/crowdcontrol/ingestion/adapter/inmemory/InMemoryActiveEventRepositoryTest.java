package dk.crowdcontrol.ingestion.adapter.inmemory;

import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

/** Deleting ended events from {@link InMemoryActiveEventRepository} (ID-39). */
class InMemoryActiveEventRepositoryTest
{
  private static final Instant NOW = Instant.parse("2026-12-02T12:00:00Z");

  private final InMemoryActiveEventRepository repository = new InMemoryActiveEventRepository();

  @Test
  void deleteEndedBefore_removesOnlyEventsThatEndedBeforeTheTime()
  {
    Event ended = eventEndingAt(NOW.minusSeconds(1));
    Event endsNow = eventEndingAt(NOW);
    Event running = eventEndingAt(NOW.plus(Duration.ofHours(2)));
    repository.createOrReplace(ended);
    repository.createOrReplace(endsNow);
    repository.createOrReplace(running);

    int deleted = repository.deleteEndedBefore(NOW);

    assertEquals(1, deleted);
    assertTrue(repository.findById(ended.getId()).isEmpty());
    assertTrue(repository.findById(endsNow.getId()).isPresent());
    assertTrue(repository.findById(running.getId()).isPresent());
  }

  @Test
  void deleteEndedBefore_noEndedEvents_returnsZero()
  {
    repository.createOrReplace(eventEndingAt(NOW.plus(Duration.ofHours(1))));

    assertEquals(0, repository.deleteEndedBefore(NOW));
  }

  private static Event eventEndingAt(Instant end)
  {
    Boundary area = new Boundary(List.of(
        new GeoPoint(55.0, 12.0),
        new GeoPoint(55.0, 12.1),
        new GeoPoint(55.1, 12.1)));
    return new Event(UUID.randomUUID(), "Test", end.minus(Duration.ofHours(8)), end,
        Duration.ofSeconds(10), area, List.of());
  }
}
