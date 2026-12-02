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
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.time.Clock;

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
   * @param activeEventRepository InMemoryActiveEventRepository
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
   * @return the use case called by ActiveEventSync at startup
   */
  @Bean
  SyncActiveEventsUseCase syncActiveEventsUseCase(ActiveEventSource activeEventSource,
      ActiveEventRepository activeEventRepository)
  {
    return new SyncActiveEventsService(activeEventSource, activeEventRepository);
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
