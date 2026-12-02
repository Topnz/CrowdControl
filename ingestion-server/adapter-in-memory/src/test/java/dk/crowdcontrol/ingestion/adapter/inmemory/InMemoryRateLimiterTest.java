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
  /** 80 % of a 10-second send interval, as Event.minTimeBetweenPositions gives it. */
  private static final Duration EIGHT_SECONDS = Duration.ofSeconds(8);

  private final MutableClock clock = new MutableClock(Instant.parse("2026-12-01T12:00:00Z"));
  private final InMemoryRateLimiter rateLimiter = new InMemoryRateLimiter(clock);

  @Test
  void allow_firstPosition_isAllowed()
  {
    assertTrue(rateLimiter.allow(newSession(), EIGHT_SECONDS));
  }

  @Test
  void allow_justBeforeTheTimeHasPassed_isRejected()
  {
    SessionId session = newSession();
    rateLimiter.allow(session, EIGHT_SECONDS);

    clock.advance(EIGHT_SECONDS.minusMillis(1));

    assertFalse(rateLimiter.allow(session, EIGHT_SECONDS));
  }

  @Test
  void allow_exactlyWhenTheTimeHasPassed_isAllowed()
  {
    SessionId session = newSession();
    rateLimiter.allow(session, EIGHT_SECONDS);

    clock.advance(EIGHT_SECONDS);

    assertTrue(rateLimiter.allow(session, EIGHT_SECONDS));
  }

  @Test
  void allow_rejectedPosition_doesNotStartANewWait()
  {
    SessionId session = newSession();
    rateLimiter.allow(session, EIGHT_SECONDS);

    clock.advance(Duration.ofSeconds(5));
    assertFalse(rateLimiter.allow(session, EIGHT_SECONDS));

    // 8 seconds after the allowed position, not 8 seconds after the rejected one
    clock.advance(Duration.ofSeconds(3));
    assertTrue(rateLimiter.allow(session, EIGHT_SECONDS));
  }

  @Test
  void allow_devicesInEventsWithDifferentIntervals_areLimitedByTheirOwnTime()
  {
    SessionId fastEvent = newSession();
    SessionId slowEvent = newSession();
    rateLimiter.allow(fastEvent, Duration.ofSeconds(4));
    rateLimiter.allow(slowEvent, Duration.ofSeconds(48));

    clock.advance(Duration.ofSeconds(10));

    assertTrue(rateLimiter.allow(fastEvent, Duration.ofSeconds(4)));
    assertFalse(rateLimiter.allow(slowEvent, Duration.ofSeconds(48)));
  }

  @Test
  void allow_otherDevicesAreLimitedSeparately()
  {
    rateLimiter.allow(newSession(), EIGHT_SECONDS);

    assertTrue(rateLimiter.allow(newSession(), EIGHT_SECONDS));
  }

  @Test
  void allow_afterCleanupInterval_forgetsDevicesThatStoppedSending()
  {
    rateLimiter.allow(newSession(), EIGHT_SECONDS);
    rateLimiter.allow(newSession(), EIGHT_SECONDS);
    assertEquals(2, rateLimiter.size());

    clock.advance(InMemoryRateLimiter.CLEANUP_INTERVAL);
    rateLimiter.allow(newSession(), EIGHT_SECONDS);

    // Only the device that just sent is remembered
    assertEquals(1, rateLimiter.size());
  }

  @Test
  void allow_atCleanup_keepsDevicesThatAreStillLimited()
  {
    SessionId slow = newSession();
    rateLimiter.allow(slow, Duration.ofMinutes(2));

    clock.advance(InMemoryRateLimiter.CLEANUP_INTERVAL);
    rateLimiter.allow(newSession(), EIGHT_SECONDS);

    assertEquals(2, rateLimiter.size());
    assertFalse(rateLimiter.allow(slow, Duration.ofMinutes(2)));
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
