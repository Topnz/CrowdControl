package dk.crowdcontrol.ingestion.config;

import dk.crowdcontrol.ingestion.application.port.in.ApplyEventChangeUseCase;
import dk.crowdcontrol.ingestion.application.port.in.DeleteEndedEventsUseCase;
import dk.crowdcontrol.ingestion.application.port.in.GetEventInfoUseCase;
import dk.crowdcontrol.ingestion.application.port.in.ReceivePositionUseCase;
import dk.crowdcontrol.ingestion.application.port.in.SyncActiveEventsUseCase;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventRepository;
import dk.crowdcontrol.ingestion.application.port.out.ActiveEventSource;
import dk.crowdcontrol.ingestion.application.port.out.PositionPublisher;
import dk.crowdcontrol.ingestion.application.port.out.RateLimiter;
import dk.crowdcontrol.ingestion.application.service.ApplyEventChangeService;
import dk.crowdcontrol.ingestion.application.service.DeleteEndedEventsService;
import dk.crowdcontrol.ingestion.application.service.GetEventInfoService;
import dk.crowdcontrol.ingestion.application.service.ReceivePositionService;
import dk.crowdcontrol.ingestion.application.service.SyncActiveEventsService;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.time.Clock;
import java.util.Set;
import java.util.UUID;

/**
 * Creates services from the application module as Spring beans. Services deliberately
 * have no Spring annotations, so they are wired here in the composition root.
 * The out-ports are provided by the adapters (Spring finds them by type).
 */
@Configuration
class UseCaseConfig
{
  /**
   * @param rateLimiter           InMemoryRateLimiter
   * @param activeEventRepository JdbcActiveEventRepository, or InMemoryActiveEventRepository with the "offline" profile
   * @param positionPublisher     RabbitPositionPublisher, or LoggingPositionPublisher with the "offline" profile
   * @return the use case used by PositionController
   */
  @Bean
  ReceivePositionUseCase receivePositionUseCase(RateLimiter rateLimiter,
      ActiveEventRepository activeEventRepository,
      PositionPublisher positionPublisher)
  {
    return new ReceivePositionService(rateLimiter, activeEventRepository, positionPublisher);
  }

  /**
   * @param activeEventRepository JdbcActiveEventRepository, or InMemoryActiveEventRepository with the "offline" profile
   * @return the use case used by EventInfoController; the system clock decides whether an event has ended
   */
  @Bean
  GetEventInfoUseCase getEventInfoUseCase(ActiveEventRepository activeEventRepository)
  {
    return new GetEventInfoService(activeEventRepository, Clock.systemUTC());
  }

  /**
   * @param activeEventSource     ProcessingActiveEventSource, or EmptyActiveEventSource with the "offline" profile
   * @param activeEventRepository JdbcActiveEventRepository, or InMemoryActiveEventRepository with the "offline" profile
   * @param demoEventEnabled      whether DemoEventSeeder creates the demo event (crowdcontrol.demo-event.enabled)
   * @param demoEventId           the demo event's ID, which the sync must keep, since processing-server does not know it
   * @return the use case called by ActiveEventSync at startup; it also removes events processing-server
   *     no longer has (ID-35)
   */
  @Bean
  SyncActiveEventsUseCase syncActiveEventsUseCase(ActiveEventSource activeEventSource,
      ActiveEventRepository activeEventRepository,
      @Value("${crowdcontrol.demo-event.enabled:false}") boolean demoEventEnabled,
      @Value("${crowdcontrol.demo-event.id}") UUID demoEventId)
  {
    Set<UUID> localEventIds = demoEventEnabled ? Set.of(demoEventId) : Set.of();
    return new SyncActiveEventsService(activeEventSource, activeEventRepository, localEventIds);
  }

  /**
   * @param activeEventRepository JdbcActiveEventRepository, or InMemoryActiveEventRepository with the "offline" profile
   * @return the use case called by EndedEventCleaner at startup and at a fixed interval (ID-39)
   */
  @Bean
  DeleteEndedEventsUseCase deleteEndedEventsUseCase(ActiveEventRepository activeEventRepository)
  {
    return new DeleteEndedEventsService(activeEventRepository, Clock.systemUTC());
  }

  /**
   * @param activeEventRepository JdbcActiveEventRepository, or InMemoryActiveEventRepository with the "offline" profile
   * @return the use case called by EventChangeListener for each event change from processing-server (ID-23)
   */
  @Bean
  ApplyEventChangeUseCase applyEventChangeUseCase(ActiveEventRepository activeEventRepository)
  {
    return new ApplyEventChangeService(activeEventRepository);
  }
}
