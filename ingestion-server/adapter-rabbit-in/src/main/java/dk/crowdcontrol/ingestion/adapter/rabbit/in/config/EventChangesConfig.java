package dk.crowdcontrol.ingestion.adapter.rabbit.in.config;

import org.springframework.amqp.core.Binding;
import org.springframework.amqp.core.BindingBuilder;
import org.springframework.amqp.core.Queue;
import org.springframework.amqp.core.TopicExchange;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.context.annotation.Profile;

/**
 * The event-changes exchange (C# -> Java, contracts/asyncapi/messaging.yaml) and ingestion's own
 * queue bound to it with event.*, so EventCreated, EventUpdated and EventDeleted all arrive (ID-23).
 * Spring Boot declares them in RabbitMQ on the first connection; processing-server declares the
 * exchange with the same arguments, so either side may start first. The queue is durable, so
 * changes made while ingestion-server is down are waiting when it starts.
 */
@Configuration
@Profile("!offline")
public class EventChangesConfig
{
  /**
   * @param name the exchange's name (crowdcontrol.rabbitmq.event-changes-exchange)
   * @return the durable topic exchange
   */
  @Bean
  public TopicExchange eventChangesExchange(@Value("${crowdcontrol.rabbitmq.event-changes-exchange}") String name)
  {
    return new TopicExchange(name, true, false);
  }

  /**
   * @param name the queue's name (crowdcontrol.rabbitmq.event-changes-queue)
   * @return the durable queue
   */
  @Bean
  public Queue eventChangesQueue(@Value("${crowdcontrol.rabbitmq.event-changes-queue}") String name)
  {
    return new Queue(name);
  }

  /**
   * @param eventChangesQueue    ingestion's queue
   * @param eventChangesExchange the event-changes exchange
   * @return the binding for every event.* routing key
   */
  @Bean
  public Binding eventChangesBinding(Queue eventChangesQueue, TopicExchange eventChangesExchange)
  {
    return BindingBuilder.bind(eventChangesQueue).to(eventChangesExchange).with("event.*");
  }
}
