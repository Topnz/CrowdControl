package dk.crowdcontrol.ingestion.adapter.rest;

import dk.crowdcontrol.ingestion.application.port.in.OutsideActiveEventException;
import dk.crowdcontrol.ingestion.application.port.in.RateLimitExceededException;
import dk.crowdcontrol.ingestion.application.port.in.ReceivePositionUseCase;
import dk.crowdcontrol.ingestion.domain.Position;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.TestConfiguration;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.context.annotation.Bean;
import org.springframework.http.MediaType;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.test.web.servlet.ResultActions;

import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

/**
 * Tests POST /positions over HTTP (MockMvc): the status codes promised by
 * contracts/openapi/ingestion-api.yaml (202, 400, 422, 429) and the body's limits.
 */
@WebMvcTest(PositionController.class)
class PositionControllerTest
{
  private static final UUID RATE_LIMITED_EVENT = UUID.fromString("00000000-0000-0000-0000-000000000429");
  private static final UUID OUTSIDE_EVENT = UUID.fromString("00000000-0000-0000-0000-000000000422");
  private static final UUID SESSION = UUID.fromString("0190a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

  @Autowired
  private MockMvc mockMvc;

  @Autowired
  private RecordingUseCase useCase;

  @BeforeEach
  void clear()
  {
    useCase.received.clear();
  }

  @Test
  void validPositionGives202AndIsPassedOnWithItsEvent() throws Exception
  {
    UUID eventId = UUID.randomUUID();

    send(body(eventId, "55.68", "12.57", "5")).andExpect(status().isAccepted());

    Received received = useCase.received.getFirst();
    assertEquals(eventId, received.eventId());
    assertEquals(SESSION, received.position().getSessionId().getValue());
    assertEquals(55.68, received.position().getGeoPoint().getLatitude());
    assertEquals(12.57, received.position().getGeoPoint().getLongitude());
    assertEquals(5, received.position().getAccuracy());
    assertEquals(Instant.parse("2026-07-01T12:00:00Z"), received.position().getTimestamp());
  }

  // The limits of the coordinates and an accuracy of 0 are valid values
  @Test
  void coordinatesAtTheirLimitsAndAccuracyZeroGive202() throws Exception
  {
    send(body(UUID.randomUUID(), "-90", "-180", "0")).andExpect(status().isAccepted());
    send(body(UUID.randomUUID(), "90", "180", "0")).andExpect(status().isAccepted());
  }

  @ParameterizedTest
  @ValueSource(strings = {"-90.0001", "90.0001"})
  void latitudeJustOutsideItsRangeGives400(String latitude) throws Exception
  {
    send(body(UUID.randomUUID(), latitude, "12.57", "5")).andExpect(status().isBadRequest());
    assertEquals(0, useCase.received.size());
  }

  @ParameterizedTest
  @ValueSource(strings = {"-180.0001", "180.0001"})
  void longitudeJustOutsideItsRangeGives400(String longitude) throws Exception
  {
    send(body(UUID.randomUUID(), "55.68", longitude, "5")).andExpect(status().isBadRequest());
    assertEquals(0, useCase.received.size());
  }

  @Test
  void negativeAccuracyGives400() throws Exception
  {
    send(body(UUID.randomUUID(), "55.68", "12.57", "-0.1")).andExpect(status().isBadRequest());
    assertEquals(0, useCase.received.size());
  }

  @Test
  void missingFieldGives400() throws Exception
  {
    send("""
        {"sessionId": "%s", "eventId": "%s", "latitude": 55.68, "longitude": 12.57, "timestamp": "2026-07-01T12:00:00Z"}
        """.formatted(SESSION, UUID.randomUUID()))
        .andExpect(status().isBadRequest());
    assertEquals(0, useCase.received.size());
  }

  @Test
  void emptyBodyGives400() throws Exception
  {
    send("").andExpect(status().isBadRequest());
  }

  @Test
  void sessionIdThatIsNotAUuidGives400() throws Exception
  {
    send(body(UUID.randomUUID(), "55.68", "12.57", "5").replace(SESSION.toString(), "not-a-uuid"))
        .andExpect(status().isBadRequest());
  }

  @Test
  void positionOutsideTheEventGives422() throws Exception
  {
    send(body(OUTSIDE_EVENT, "55.68", "12.57", "5")).andExpect(status().isUnprocessableContent());
  }

  @Test
  void tooManyPositionsGive429() throws Exception
  {
    send(body(RATE_LIMITED_EVENT, "55.68", "12.57", "5")).andExpect(status().isTooManyRequests());
  }

  private ResultActions send(String json) throws Exception
  {
    return mockMvc.perform(post("/positions").contentType(MediaType.APPLICATION_JSON).content(json));
  }

  private static String body(UUID eventId, String latitude, String longitude, String accuracy)
  {
    return """
        {"sessionId": "%s", "eventId": "%s", "latitude": %s, "longitude": %s, "accuracy": %s, "timestamp": "2026-07-01T12:00:00Z"}
        """.formatted(SESSION, eventId, latitude, longitude, accuracy);
  }

  record Received(Position position, UUID eventId)
  {
  }

  /** Records what it receives; two fixed event IDs make it throw like the real use case. */
  static class RecordingUseCase implements ReceivePositionUseCase
  {
    final List<Received> received = new ArrayList<>();

    @Override
    public void receivePosition(Position position, UUID eventId)
    {
      if (eventId.equals(RATE_LIMITED_EVENT))
        throw new RateLimitExceededException();
      if (eventId.equals(OUTSIDE_EVENT))
        throw new OutsideActiveEventException("The position is outside the event");
      received.add(new Received(position, eventId));
    }
  }

  @TestConfiguration
  static class FakeUseCaseConfig
  {
    @Bean
    RecordingUseCase receivePositionUseCase()
    {
      return new RecordingUseCase();
    }
  }
}
