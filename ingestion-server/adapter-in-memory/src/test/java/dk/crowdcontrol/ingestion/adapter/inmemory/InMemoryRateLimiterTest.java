package dk.crowdcontrol.ingestion.adapter.inmemory;

import dk.crowdcontrol.ingestion.domain.SessionId;
import org.junit.jupiter.api.Test;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

/** Rate limiting per device (ID-28) and that sessionIds are not kept longer than needed. */
class InMemoryRateLimiterTest
{
  private static final Duration MIN_INTERVAL = Duration.ofSeconds(1);

  private final MutableClock clock = new MutableClock(Instant.parse("2026-12-01T12:00:00Z"));
  private final InMemoryRateLimiter rateLimiter = new InMemoryRateLimiter(MIN_INTERVAL, clock);

  @Test
  void allow_firstPosition_isAllowed()
  {
    assertTrue(rateLimiter.allow(newSession()));
  }

  @Test
  void allow_secondPositionWithinInterval_isRejected()
  {
    SessionId session = newSession();
    rateLimiter.allow(session);

    clock.advance(Duration.ofMillis(500));

    assertFalse(rateLimiter.allow(session));
  }

  @Test
  void allow_secondPositionAfterInterval_isAllowed()
  {
    SessionId session = newSession();
    rateLimiter.allow(session);

    clock.advance(MIN_INTERVAL);

    assertTrue(rateLimiter.allow(session));
  }

  @Test
  void allow_otherDevicesAreLimitedSeparately()
  {
    rateLimiter.allow(newSession());

    assertTrue(rateLimiter.allow(newSession()));
  }

  @Test
  void allow_afterInterval_forgetsDevicesThatStoppedSending()
  {
    rateLimiter.allow(newSession());
    rateLimiter.allow(newSession());
    assertEquals(2, rateLimiter.size());

    clock.advance(MIN_INTERVAL);
    rateLimiter.allow(newSession());

    // Only the device that just sent is remembered
    assertEquals(1, rateLimiter.size());
  }

  @Test
  void allow_withinInterval_keepsDevicesThatAreStillLimited()
  {
    SessionId session = newSession();
    rateLimiter.allow(session);

    clock.advance(Duration.ofMillis(500));
    rateLimiter.allow(newSession());

    assertEquals(2, rateLimiter.size());
    assertFalse(rateLimiter.allow(session));
  }

  private static SessionId newSession()
  {
    return new SessionId(UUID.randomUUID());
  }

  /** A clock the test can move forward. */
  private static final class MutableClock extends Clock
  {
    private Instant now;

    MutableClock(Instant start)
    {
      this.now = start;
    }

    void advance(Duration duration)
    {
      now = now.plus(duration);
    }

    @Override public Instant instant()
    {
      return now;
    }

    @Override public java.time.ZoneId getZone()
    {
      return ZoneOffset.UTC;
    }

    @Override public Clock withZone(java.time.ZoneId zone)
    {
      return this;
    }
  }
}
