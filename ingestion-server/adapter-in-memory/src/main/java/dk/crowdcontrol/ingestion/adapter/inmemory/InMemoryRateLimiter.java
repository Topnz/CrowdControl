package dk.crowdcontrol.ingestion.adapter.inmemory;

import dk.crowdcontrol.ingestion.application.port.out.RateLimiter;
import dk.crowdcontrol.ingestion.domain.SessionId;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.HashMap;
import java.util.Map;

/**
 * Allows at most one position per sessionId within minInterval.
 * Remembers only in memory, so it works as long as a single ingestion-server is running.
 * <p>
 * A sessionId is only kept while it matters: once minInterval has passed since its last
 * accepted position, a missing entry gives the same answer as the old one, so the entry is
 * removed. This keeps the pseudonymous IDs from outliving "stop" and the end of the event,
 * and keeps the map from growing by one entry per device forever.
 */
@Component
public class InMemoryRateLimiter implements RateLimiter
{
  private final Map<SessionId, Instant> lastAllowed = new HashMap<>();
  private final Duration minInterval;
  private final Clock clock;
  private Instant lastCleanup;

  /**
   * @param minInterval minimum time between two accepted positions from the same device
   *                    (crowdcontrol.rate-limit.min-interval)
   */
  @Autowired
  public InMemoryRateLimiter(@Value("${crowdcontrol.rate-limit.min-interval}") Duration minInterval)
  {
    this(minInterval, Clock.systemUTC());
  }

  /**
   * @param minInterval minimum time between two accepted positions from the same device
   * @param clock       the clock to read the time from; a fixed clock in tests
   */
  public InMemoryRateLimiter(Duration minInterval, Clock clock)
  {
    this.minInterval = minInterval;
    this.clock = clock;
    this.lastCleanup = clock.instant();
  }

  /**
   * {@inheritDoc}
   * <p>
   * synchronized, so "read last time, compare, store new time" happens as one step.
   * Otherwise two simultaneous requests from the same device could both be allowed.
   */
  @Override public synchronized boolean allow(SessionId sessionId)
  {
    Instant now = clock.instant();
    removeExpiredEntries(now);

    Instant last = lastAllowed.get(sessionId);

    // First position from the device, or at least minInterval has passed since the last one
    if (last == null || isExpired(last, now))
    {
      lastAllowed.put(sessionId, now);
      return true;
    }
    return false;
  }

  /** @return how many sessionIds are remembered right now */
  synchronized int size()
  {
    return lastAllowed.size();
  }

  /**
   * Removes the sessionIds whose minInterval has passed. Runs at most once per minInterval,
   * so the cost of going through the map is spread over many calls.
   */
  private void removeExpiredEntries(Instant now)
  {
    if (!isExpired(lastCleanup, now))
      return;

    lastAllowed.values().removeIf(last -> isExpired(last, now));
    lastCleanup = now;
  }

  private boolean isExpired(Instant last, Instant now)
  {
    return !now.isBefore(last.plus(minInterval));
  }
}
