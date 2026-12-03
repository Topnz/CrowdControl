package dk.crowdcontrol.ingestion.application.service;

import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.domain.Event;
import org.junit.jupiter.api.Test;

import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.Optional;
import java.util.Set;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;

/**
 * Tests {@link DeleteEndedEventsService}: that it asks the repository to delete the events that
 * ended before the clock's current time, and returns the repository's count.
 */
class DeleteEndedEventsServiceTest
{
  private static final Instant NOW = Instant.parse("2026-12-02T12:00:00Z");

  private final FakeActiveEventRepository repository = new FakeActiveEventRepository();
  private final DeleteEndedEventsService service =
      new DeleteEndedEventsService(repository, Clock.fixed(NOW, ZoneOffset.UTC));

  @Test
  void deleteEndedEvents_usesTheCurrentTimeAsCutOff()
  {
    service.deleteEndedEvents();

    assertEquals(NOW, repository.cutOff);
  }

  @Test
  void deleteEndedEvents_returnsTheNumberDeleted()
  {
    repository.deletedCount = 3;

    assertEquals(3, service.deleteEndedEvents());
  }

  /** Records the cut-off it was called with and returns a count set by the test. */
  private static class FakeActiveEventRepository implements ActiveEventRepository
  {
    Instant cutOff;
    int deletedCount;

    @Override public Optional<Event> findById(UUID eventId)
    {
      throw new UnsupportedOperationException("not used by this test");
    }

    @Override public Set<UUID> findAllIds()
    {
      throw new UnsupportedOperationException("not used by this test");
    }

    @Override public void createOrReplace(Event event)
    {
      throw new UnsupportedOperationException("not used by this test");
    }

    @Override public void delete(UUID eventId)
    {
      throw new UnsupportedOperationException("not used by this test");
    }

    @Override public int deleteEndedBefore(Instant time)
    {
      cutOff = time;
      return deletedCount;
    }
  }
}
