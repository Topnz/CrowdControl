package dk.crowdcontrol.ingestion.application.port.out;

import dk.crowdcontrol.ingestion.domain.SessionId;

import java.time.Duration;

/**
 * Out-port: limits how often one device may send positions (ID-28), so
 * the overview cannot be manipulated. How long a device must wait is decided by the
 * event (Event.minTimeBetweenPositions); the rate limiter only remembers when each device sent.
 */
public interface RateLimiter
{
  /**
   * Registers a position from the device and decides whether it may be accepted.
   * An allowed position starts a new wait of minTimeBetween; a rejected one does not.
   *
   * @param sessionId      the device's session ID
   * @param minTimeBetween the least time that must pass after the device's last allowed position
   * @return true if the position may be accepted; false if the device has sent too often
   */
  boolean allow(SessionId sessionId, Duration minTimeBetween);
}
