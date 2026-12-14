package dk.crowdcontrol.ingestion.adapter.rabbit.in;

import dk.crowdcontrol.ingestion.application.port.in.ApplyEventChangeUseCase;
import dk.crowdcontrol.ingestion.domain.Event;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import dk.crowdcontrol.ingestion.domain.Zone;
import org.junit.jupiter.api.Test;
import org.springframework.amqp.AmqpRejectAndDontRequeueException;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.core.MessageProperties;
import tools.jackson.databind.json.JsonMapper;

import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

/**
 * Tests {@link EventChangeListener} without RabbitMQ: it is called with a message as processing-server
 * publishes it (contracts/schemas/rabbitMQ/EventCreated.v1.json) and a routing key.
 */
class EventChangeListenerTest
{
  private static final UUID EVENT_ID = UUID.fromString("0193b1e2-7c1a-7000-8000-000000000001");
  private static final UUID ZONE_ID = UUID.fromString("0193b1e2-7c1a-7000-8000-000000000002");

  // Same JSON as RabbitMqEventChangePublisher in C# writes (camelCase, UTC with Z)
  private static final String EVENT_JSON = """
      {
        "eventId": "0193b1e2-7c1a-7000-8000-000000000001",
        "name": "Roskilde",
        "startTime": "2026-07-01T10:00:00Z",
        "endTime": "2026-07-01T22:00:00Z",
        "sendIntervalSeconds": 10,
        "area": [
          { "latitude": 55.61, "longitude": 12.08 },
          { "latitude": 55.61, "longitude": 12.10 },
          { "latitude": 55.63, "longitude": 12.09 }
        ],
        "zones": [
          { "zoneId": "0193b1e2-7c1a-7000-8000-000000000002", "name": "Orange Scene",
            "area": [
              { "latitude": 55.611, "longitude": 12.085 },
              { "latitude": 55.611, "longitude": 12.095 },
              { "latitude": 55.62, "longitude": 12.09 }
            ] }
        ]
      }
      """;

  private final FakeApplyEventChangeUseCase useCase = new FakeApplyEventChangeUseCase();
  private final EventChangeListener listener = new EventChangeListener(useCase, JsonMapper.builder().build());

  @Test
  void onMessage_eventCreated_storesTheWholeEvent()
  {
    listener.onMessage(message(EventChangeListener.CREATED, EVENT_JSON));

    Event event = useCase.createdOrUpdated.getFirst();
    assertEquals(EVENT_ID, event.getId());
    assertEquals("Roskilde", event.getName());
    assertEquals(Instant.parse("2026-07-01T10:00:00Z"), event.getStartTime());
    assertEquals(Instant.parse("2026-07-01T22:00:00Z"), event.getEndTime());
    assertEquals(Duration.ofSeconds(10), event.getSendInterval());
    List<GeoPoint> area = event.getPerimeter().getGeoPoints();
    assertEquals(3, area.size());
    assertEquals(12.10, area.get(1).getLongitude());
    Zone zone = event.getZones().getFirst();
    assertEquals(ZONE_ID, zone.getId());
    assertEquals("Orange Scene", zone.getName());
  }

  // An event without zones is stored with an empty list; the field itself must be there
  @Test
  void onMessage_eventWithoutZones_storesItWithNoZones()
  {
    String withoutZones = EVENT_JSON.substring(0, EVENT_JSON.indexOf("\"zones\"")) + "\"zones\": [] }";

    listener.onMessage(message(EventChangeListener.CREATED, withoutZones));

    assertEquals(List.of(), useCase.createdOrUpdated.getFirst().getZones());
  }

  @Test
  void onMessage_missingZones_isDiscarded()
  {
    String withoutZonesField = EVENT_JSON.substring(0, EVENT_JSON.lastIndexOf("],", EVENT_JSON.indexOf("\"zones\"")) + 1) + " }";

    assertThrows(AmqpRejectAndDontRequeueException.class,
        () -> listener.onMessage(message(EventChangeListener.CREATED, withoutZonesField)));
    assertNothingApplied();
  }

  @Test
  void onMessage_eventUpdated_storesTheEvent()
  {
    listener.onMessage(message(EventChangeListener.UPDATED, EVENT_JSON));

    assertEquals(EVENT_ID, useCase.createdOrUpdated.getFirst().getId());
  }

  @Test
  void onMessage_eventDeleted_removesTheEvent()
  {
    listener.onMessage(message(EventChangeListener.DELETED, "{\"eventId\":\"" + EVENT_ID + "\"}"));

    assertEquals(List.of(EVENT_ID), useCase.deleted);
  }

  @Test
  void onMessage_unknownRoutingKey_isDiscarded()
  {
    assertThrows(AmqpRejectAndDontRequeueException.class,
        () -> listener.onMessage(message("event.renamed", EVENT_JSON)));
    assertNothingApplied();
  }

  @Test
  void onMessage_invalidJson_isDiscarded()
  {
    assertThrows(AmqpRejectAndDontRequeueException.class,
        () -> listener.onMessage(message(EventChangeListener.CREATED, "{ not json")));
    assertNothingApplied();
  }

  @Test
  void onMessage_missingArea_isDiscarded()
  {
    String withoutArea = EVENT_JSON.replaceFirst("\"area\": \\[[^]]*],", "");

    assertThrows(AmqpRejectAndDontRequeueException.class,
        () -> listener.onMessage(message(EventChangeListener.CREATED, withoutArea)));
    assertNothingApplied();
  }

  @Test
  void onMessage_endBeforeStart_isDiscarded()
  {
    String endBeforeStart = EVENT_JSON.replace("2026-07-01T22:00:00Z", "2026-07-01T09:00:00Z");

    assertThrows(AmqpRejectAndDontRequeueException.class,
        () -> listener.onMessage(message(EventChangeListener.UPDATED, endBeforeStart)));
    assertNothingApplied();
  }

  private void assertNothingApplied()
  {
    assertTrue(useCase.createdOrUpdated.isEmpty());
    assertTrue(useCase.deleted.isEmpty());
  }

  private static Message message(String routingKey, String json)
  {
    MessageProperties properties = new MessageProperties();
    properties.setReceivedRoutingKey(routingKey);
    properties.setContentType(MessageProperties.CONTENT_TYPE_JSON);
    return new Message(json.getBytes(StandardCharsets.UTF_8), properties);
  }

  /** Records the changes the listener applies. */
  private static class FakeApplyEventChangeUseCase implements ApplyEventChangeUseCase
  {
    final List<Event> createdOrUpdated = new ArrayList<>();
    final List<UUID> deleted = new ArrayList<>();

    @Override public void eventCreatedOrUpdated(Event event)
    {
      createdOrUpdated.add(event);
    }

    @Override public void eventDeleted(UUID eventId)
    {
      deleted.add(eventId);
    }
  }
}
