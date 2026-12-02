package dk.crowdcontrol.ingestion.adapter.rabbit.in;

import dk.crowdcontrol.ingestion.adapter.rabbit.in.dto.EventDeletedMessage;
import dk.crowdcontrol.ingestion.adapter.rabbit.in.dto.EventMessage;
import dk.crowdcontrol.ingestion.application.port.in.ApplyEventChangeUseCase;
import dk.crowdcontrol.ingestion.domain.Event;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.amqp.AmqpRejectAndDontRequeueException;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.context.annotation.Profile;
import org.springframework.stereotype.Component;
import tools.jackson.core.JacksonException;
import tools.jackson.databind.json.JsonMapper;

import java.util.Objects;
import java.util.UUID;

/**
 * Listens to ingestion's queue on the event-changes exchange (contracts/asyncapi/messaging.yaml)
 * and applies EventCreated, EventUpdated and EventDeleted, so a new or changed event accepts
 * positions without a restart (ID-23). The routing key says which message it is.
 * <p>
 * A message that can never be applied (invalid JSON, a missing field, data the domain rejects or
 * an unknown routing key) is logged and discarded, so it does not go round forever. Other errors,
 * e.g. event-db being down, are thrown, so the message is retried (see
 * spring.rabbitmq.listener.simple.retry in application.properties).
 */
@Component
@Profile("!offline")
public class EventChangeListener
{
  static final String CREATED = "event.created";
  static final String UPDATED = "event.updated";
  static final String DELETED = "event.deleted";

  private static final Logger log = LoggerFactory.getLogger(EventChangeListener.class);

  private final ApplyEventChangeUseCase applyEventChangeUseCase;
  private final JsonMapper jsonMapper;

  /**
   * @param applyEventChangeUseCase stores or removes the event
   * @param jsonMapper              reads the message body (Spring Boot's mapper)
   */
  public EventChangeListener(ApplyEventChangeUseCase applyEventChangeUseCase, JsonMapper jsonMapper)
  {
    this.applyEventChangeUseCase = applyEventChangeUseCase;
    this.jsonMapper = jsonMapper;
  }

  /**
   * @param message the message from RabbitMQ, with the routing key it was published with
   * @throws AmqpRejectAndDontRequeueException if the message can never be applied
   */
  @RabbitListener(queues = "${crowdcontrol.rabbitmq.event-changes-queue}")
  public void onMessage(Message message)
  {
    String routingKey = message.getMessageProperties().getReceivedRoutingKey();
    try
    {
      switch (routingKey == null ? "" : routingKey)
      {
        case CREATED, UPDATED ->
        {
          Event event = EventMessageMapper.toDomain(jsonMapper.readValue(message.getBody(), EventMessage.class));
          applyEventChangeUseCase.eventCreatedOrUpdated(event);
          log.info("Event {} {} from processing-server", event.getId(),
              CREATED.equals(routingKey) ? "created" : "updated");
        }
        case DELETED ->
        {
          EventDeletedMessage deleted = jsonMapper.readValue(message.getBody(), EventDeletedMessage.class);
          UUID eventId = Objects.requireNonNull(deleted.eventId(), "eventId");
          applyEventChangeUseCase.eventDeleted(eventId);
          log.info("Event {} deleted from processing-server", eventId);
        }
        default -> throw reject("unknown routing key " + routingKey, null);
      }
    }
    catch (JacksonException | IllegalArgumentException | NullPointerException e)
    {
      throw reject("invalid " + routingKey + " message: " + e.getMessage(), e);
    }
  }

  private static AmqpRejectAndDontRequeueException reject(String reason, Exception cause)
  {
    log.warn("Discarded a message from event-changes: {}", reason);
    return new AmqpRejectAndDontRequeueException(reason, cause);
  }
}
