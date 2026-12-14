package dk.crowdcontrol.ingestion.domain;

import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

/** Tests {@link Event}: the time span (start included, end not) and the rate limit, 80 % of the send interval (ID-28). */
class EventTest
{
  private static final Instant START = Instant.parse("2026-07-01T10:00:00Z");
  private static final Instant END = Instant.parse("2026-07-01T22:00:00Z");
  private static final Boundary AREA =
      new Boundary(List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1)));

  @Test
  void minTimeBetweenPositionsIs80PercentOfTheSendInterval()
  {
    assertEquals(Duration.ofSeconds(8), eventWithInterval(Duration.ofSeconds(10)).minTimeBetweenPositions());
    assertEquals(Duration.ofSeconds(48), eventWithInterval(Duration.ofSeconds(60)).minTimeBetweenPositions());
  }

  @Test
  void minTimeBetweenPositionsKeepsMilliseconds()
  {
    // 80 % of 1 second is 800 ms, not rounded down to 0 seconds
    assertEquals(Duration.ofMillis(800), eventWithInterval(Duration.ofSeconds(1)).minTimeBetweenPositions());
  }

  @Test
  void endEqualToStartIsRejected()
  {
    assertThrows(IllegalArgumentException.class, () -> new Event(UUID.randomUUID(), "Festival",
        START, START, Duration.ofSeconds(30), AREA, List.of()));
  }

  @Test
  void endBeforeStartIsRejected()
  {
    assertThrows(IllegalArgumentException.class, () -> new Event(UUID.randomUUID(), "Festival",
        START, START.minusSeconds(1), Duration.ofSeconds(30), AREA, List.of()));
  }

  // The start time is included and the end time is not
  @Test
  void isActiveFromTheStartTimeUntilJustBeforeTheEndTime()
  {
    Event event = eventWithInterval(Duration.ofSeconds(30));

    assertFalse(event.isActiveAt(START.minusMillis(1)));
    assertTrue(event.isActiveAt(START));
    assertTrue(event.isActiveAt(END.minusMillis(1)));
    assertFalse(event.isActiveAt(END));
  }

  @Test
  void eventWithoutZonesFindsNoZones()
  {
    assertEquals(List.of(), eventWithInterval(Duration.ofSeconds(30)).zonesContaining(new GeoPoint(0.6, 0.4)));
  }

  private static Event eventWithInterval(Duration sendInterval)
  {
    return new Event(UUID.randomUUID(), "Festival", START, END, sendInterval, AREA, List.of());
  }
}
