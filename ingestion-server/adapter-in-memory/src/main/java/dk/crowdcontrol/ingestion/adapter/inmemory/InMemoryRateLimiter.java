package dk.crowdcontrol.ingestion.adapter.inmemory;

import dk.crowdcontrol.ingestion.application.port.out.RateLimiter;
import dk.crowdcontrol.ingestion.domain.SessionId;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Component;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.HashMap;
import java.util.Map;

/**
 * Allows a position from a sessionId when the time the caller asked for (minTimeBetween)
 * has passed since its last allowed position. The time comes from the event
 * (Event.minTimeBetweenPositions), so it can differ between devices.
 * Remembers only in memory, so it works as long as a single ingestion-server is running.
 * <p>
 * For each sessionId it stores the earliest time its next position is allowed. Once that
 * time has passed, a missing entry gives the same answer, so the entry is removed. This keeps
 * the pseudonymous IDs from outliving "stop" and the end of the event, and keeps the map from
 * growing by one entry per device forever.
 */
@Component
public class InMemoryRateLimiter implements RateLimiter
{
  /** How often expired sessionIds are removed at most, so the map is not scanned on every call. */
  static final Duration CLEANUP_INTERVAL = Duration.ofMinutes(1);

  private final Map<SessionId, Instant> nextAllowed = new HashMap<>();
  private final Clock clock;
  private Instant lastCleanup;

  /** Uses the system clock. */
  @Autowired
  public InMemoryRateLimiter()
  {
    this(Clock.systemUTC());
  }

  /** @param clock the clock to read the time from; a clock the test can move in tests */
  public InMemoryRateLimiter(Clock clock)
  {
    this.clock = clock;
    this.lastCleanup = clock.instant();
  }

  /**
   * {@inheritDoc}
   * <p>
   * synchronized, so "read the time, compare, store the new time" happens as one step.
   * Otherwise two simultaneous requests from the same device could both be allowed.
   */
  @Override public synchronized boolean allow(SessionId sessionId, Duration minTimeBetween)
  {
    Instant now = clock.instant();
    removeExpiredEntries(now);

    Instant next = nextAllowed.get(sessionId);

    // First position from the device, or the wait after its last allowed position is over
    if (next == null || hasPassed(next, now))
    {
      nextAllowed.put(sessionId, now.plus(minTimeBetween));
      return true;
    }
    return false;
  }

  /** @return how many sessionIds are remembered right now */
  synchronized int size()
  {
    return nextAllowed.size();
  }

  /**
   * Removes the sessionIds whose wait is over. Runs at most once per CLEANUP_INTERVAL,
   * so a sessionId is forgotten at most that long after it stopped mattering.
   */
  private void removeExpiredEntries(Instant now)
  {
    if (!hasPassed(lastCleanup.plus(CLEANUP_INTERVAL), now))
      return;

    nextAllowed.values().removeIf(next -> hasPassed(next, now));
    lastCleanup = now;
  }

  /** @return true if now is at or after the given time */
  private static boolean hasPassed(Instant time, Instant now)
  {
    return !now.isBefore(time);
  }
}
