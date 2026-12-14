package dk.crowdcontrol.ingestion.adapter.rabbit.out;

import dk.crowdcontrol.ingestion.adapter.rabbit.out.dto.PosData;
import dk.crowdcontrol.ingestion.domain.FilteredPosition;
import dk.crowdcontrol.ingestion.domain.GeoPoint;
import dk.crowdcontrol.ingestion.domain.Position;
import dk.crowdcontrol.ingestion.domain.SessionId;
import org.junit.jupiter.api.Test;
import org.springframework.amqp.rabbit.core.RabbitTemplate;

import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;

/**
 * Tests {@link RabbitPositionPublisher} without RabbitMQ: each position goes to the configured
 * positions queue (default exchange) as a PosData, once per publish.
 */
class RabbitPositionPublisherTest
{
  private final RecordingTemplate template = new RecordingTemplate();
  private final RabbitPositionPublisher publisher = new RabbitPositionPublisher(template, "positions");

  @Test
  void publish_onePosition_sendsItToThePositionsQueue()
  {
    FilteredPosition position = position();

    publisher.publish(position);

    Sent sent = template.sent.getFirst();
    assertEquals("positions", sent.routingKey());
    PosData data = (PosData) sent.body();
    assertEquals(position.getEventId(), data.eventId());
    assertEquals(position.getPosition().getSessionId().getValue(), data.sessionId());
  }

  @Test
  void publish_severalPositions_sendsOneMessageEach()
  {
    publisher.publish(position());
    publisher.publish(position());
    publisher.publish(position());

    assertEquals(3, template.sent.size());
  }

  private static FilteredPosition position()
  {
    Position position = new Position(new SessionId(UUID.randomUUID()), new GeoPoint(55.86, 9.85), 8.5,
        Instant.parse("2026-10-24T18:22:18Z"));
    return new FilteredPosition(position, UUID.randomUUID(), List.of());
  }

  record Sent(String routingKey, Object body)
  {
  }

  /** Records what would be sent instead of connecting to RabbitMQ. */
  private static class RecordingTemplate extends RabbitTemplate
  {
    final List<Sent> sent = new ArrayList<>();

    @Override
    public void convertAndSend(String routingKey, Object object)
    {
      sent.add(new Sent(routingKey, object));
    }
  }
}
