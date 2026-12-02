package dk.crowdcontrol.ingestion.application.port.in;

import dk.crowdcontrol.ingestion.domain.Event;

import java.util.UUID;

/**
 * In-port: give the mobile app the settings of an event (GET /events/{eventId}), so it knows
 * how often to send its position (ID-29) and when the event ends.
 * Called by the REST adapter and implemented by GetEventInfoService.
 */
public interface GetEventInfoUseCase
{
  /**
   * @param eventId the event the mobile app was opened for (?event= in the link)
   * @return the event, if it is upcoming or running
   * @throws EventNotFoundException if the event is not known or has ended
   */
  Event getEventInfo(UUID eventId);
}
