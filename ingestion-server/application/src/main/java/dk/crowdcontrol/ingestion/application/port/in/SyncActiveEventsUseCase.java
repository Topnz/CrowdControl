package dk.crowdcontrol.ingestion.application.port.in;

/**
 * In-port: fetch all active events from processing-server and store them, so positions can be
 * checked against them (ID-13). Called by ActiveEventSync at startup and implemented by
 * SyncActiveEventsService.
 */
public interface SyncActiveEventsUseCase
{
  /**
   * Fetches the active events and stores each one, replacing an event with the same ID. Stored
   * events that processing-server no longer returns are removed (e.g. deleted while RabbitMQ was
   * down, ID-35), except events that only exist in ingestion-server, such as the demo event.
   *
   * @return the number of active events received from processing-server and stored in this call
   */
  int sync();
}
