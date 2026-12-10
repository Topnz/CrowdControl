using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using Microsoft.Extensions.Logging;

namespace CrowdControl.Infrastructure.Messaging;

/// <summary>
/// Fake IEventChangePublisher for Offline and the integration tests, which run without RabbitMQ:
/// logs what would have been published to ingestion-server.
/// </summary>
public class LoggingEventChangePublisher(ILogger<LoggingEventChangePublisher> logger) : IEventChangePublisher
{
    /// <inheritdoc />
    public Task PublishCreatedAsync(Event createdEvent, CancellationToken ct)
    {
        logger.LogInformation("No RabbitMQ: would publish event.created for event {EventId}", createdEvent.Id);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task PublishUpdatedAsync(Event updatedEvent, CancellationToken ct)
    {
        logger.LogInformation("No RabbitMQ: would publish event.updated for event {EventId}", updatedEvent.Id);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task PublishDeletedAsync(Guid eventId, CancellationToken ct)
    {
        logger.LogInformation("No RabbitMQ: would publish event.deleted for event {EventId}", eventId);
        return Task.CompletedTask;
    }
}
