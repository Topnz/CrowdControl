package dk.crowdcontrol.ingestion.domain;

import org.junit.jupiter.api.Test;

import java.time.Instant;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

/** Tests {@link Position}'s accuracy (ID-40): metres, never negative; 0 is allowed. */
class PositionTest
{
  private static final SessionId SESSION = new SessionId(UUID.randomUUID());
  private static final GeoPoint POINT = new GeoPoint(55.68, 12.57);
  private static final Instant TIME = Instant.parse("2026-07-01T12:00:00Z");

  @Test
  void accuracyOfZeroIsAccepted()
  {
    assertEquals(0, new Position(SESSION, POINT, 0, TIME).getAccuracy());
  }

  @Test
  void negativeAccuracyIsRejected()
  {
    assertThrows(IllegalArgumentException.class, () -> new Position(SESSION, POINT, -0.1, TIME));
  }
}
