package dk.crowdcontrol.ingestion.adapter.rest;

import dk.crowdcontrol.ingestion.application.port.in.EventNotFoundException;
import dk.crowdcontrol.ingestion.application.port.in.GetEventInfoUseCase;
import dk.crowdcontrol.ingestion.domain.Boundary;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.TestConfiguration;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.context.annotation.Bean;
import org.springframework.test.json.JsonCompareMode;
import org.springframework.test.web.servlet.MockMvc;

import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.UUID;

import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.content;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

/**
 * Tests GET /events/{eventId} over HTTP (MockMvc): the 200 body matches EventInfo in
 * contracts/openapi/ingestion-api.yaml exactly, and an unknown event gives 404.
 */
@WebMvcTest(EventInfoController.class)
class EventInfoControllerTest
{
  private static final UUID KNOWN_ID = UUID.fromString("0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

  @Autowired
  private MockMvc mockMvc;

  @Test
  void knownEventGivesItsSettings() throws Exception
  {
    mockMvc.perform(get("/events/{eventId}", KNOWN_ID))
        .andExpect(status().isOk())
        .andExpect(content().json("""
            {
              "eventId": "0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b",
              "name": "Festival",
              "startTime": "2026-07-01T10:00:00Z",
              "endTime": "2026-07-01T22:00:00Z",
              "sendIntervalSeconds": 30
            }
            """, JsonCompareMode.STRICT));
  }

  @Test
  void unknownEventGives404() throws Exception
  {
    mockMvc.perform(get("/events/{eventId}", UUID.randomUUID()))
        .andExpect(status().isNotFound());
  }

  @Test
  void idThatIsNotAUuidGives400() throws Exception
  {
    mockMvc.perform(get("/events/{eventId}", "not-a-uuid"))
        .andExpect(status().isBadRequest());
  }

  /** A fake use case that knows only KNOWN_ID, so the controller is tested without the service. */
  @TestConfiguration
  static class FakeUseCaseConfig
  {
    @Bean
    GetEventInfoUseCase getEventInfoUseCase()
    {
      Event event = new Event(KNOWN_ID, "Festival",
          Instant.parse("2026-07-01T10:00:00Z"), Instant.parse("2026-07-01T22:00:00Z"),
          Duration.ofSeconds(30),
          new Boundary(List.of(new GeoPoint(0, 0), new GeoPoint(0, 1), new GeoPoint(1, 1))),
          List.of());

      return eventId ->
      {
        if (!eventId.equals(KNOWN_ID))
          throw new EventNotFoundException(eventId);
        return event;
      };
    }
  }
}
