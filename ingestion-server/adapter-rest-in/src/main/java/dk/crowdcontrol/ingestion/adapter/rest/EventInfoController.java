package dk.crowdcontrol.ingestion.adapter.rest;

import dk.crowdcontrol.ingestion.adapter.rest.dto.EventInfoResponse;
import dk.crowdcontrol.ingestion.application.port.in.GetEventInfoUseCase;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

/**
 * GET /events/{eventId} from the mobile app, called on consent so the app knows the send
 * interval (ID-29) and the end time. Errors are translated in RestExceptionHandler.
 */
@RestController
public class EventInfoController
{
  private final GetEventInfoUseCase getEventInfoUseCase;

  /** @param getEventInfoUseCase the use case that looks up the event */
  public EventInfoController(GetEventInfoUseCase getEventInfoUseCase)
  {
    this.getEventInfoUseCase = getEventInfoUseCase;
  }

  /**
   * An unknown or ended event gives 404; an ID that is not a UUID gives 400 from Spring itself.
   *
   * @param eventId the event's ID from the path
   * @return 200 with the event's settings
   */
  @GetMapping("/events/{eventId}")
  public EventInfoResponse getEventInfo(@PathVariable UUID eventId)
  {
    return EventInfoResponse.from(getEventInfoUseCase.getEventInfo(eventId));
  }
}
