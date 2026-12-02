using CrowdControl.Domain;

namespace CrowdControl.Application.ManageEvent;

/// <summary>
/// Out-port: tells ingestion-server that an event was created or changed, so it accepts positions
/// for it without a restart (ID-23). Sent on the event-changes exchange as EventCreated/EventUpdated
/// (contracts/asyncapi/messaging.yaml), each with the whole event and its zones.
/// <para>
/// Implementations must not throw: the event is already saved in main-db when this is called, so a
/// failure is logged instead, and ingestion-server gets the event at its next start
/// (GET /events/active).
/// </para>
/// </summary>
public interface IEventChangePublisher
{
    /// <summary>Publishes EventCreated (routing key event.created).</summary>
    Task PublishCreatedAsync(Event createdEvent, CancellationToken ct);

    /// <summary>
    /// Publishes EventUpdated (routing key event.updated): the event itself or one of its zones
    /// was changed or created.
    /// </summary>
    Task PublishUpdatedAsync(Event updatedEvent, CancellationToken ct);
}
