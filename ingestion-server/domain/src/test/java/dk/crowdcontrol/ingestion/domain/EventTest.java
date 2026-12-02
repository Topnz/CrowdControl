package dk.crowdcontrol.ingestion.domain;

import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;

/** Tests {@link Event#minTimeBetweenPositions()}: the rate limit is 80 % of the send interval (ID-28). */
class EventTest
{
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

  private static Event eventWithInterval(Duration sendInterval)
  {
    Boundary area = new Boundary(List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1)));
    return new Event(UUID.randomUUID(), "Festival",
        Instant.parse("2026-07-01T10:00:00Z"), Instant.parse("2026-07-01T22:00:00Z"),
        sendInterval, area, List.of());
  }
}
