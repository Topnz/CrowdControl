using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CrowdControl.Infrastructure.Messaging;

/// <summary>
/// Publishes EventCreated/EventUpdated/EventDeleted on the event-changes exchange (topic, durable), which
/// ingestion-server listens to (ID-23, ID-35, contracts/asyncapi/messaging.yaml).
/// <para>
/// The connection is opened at the first publish and kept; the client restores it by itself if it
/// is lost (AutomaticRecoveryEnabled). A channel is not thread safe, so publishes take turns.
/// If RabbitMQ cannot be reached, the error is logged and nothing is thrown: the event is already
/// saved in main-db, and ingestion-server gets it at its next start (GET /events/active).
/// </para>
/// </summary>
public sealed class RabbitMqEventChangePublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqEventChangePublisher> logger) : IEventChangePublisher, IAsyncDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    private readonly RabbitMqOptions _options = options.Value;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    /// <inheritdoc />
    public Task PublishCreatedAsync(Event createdEvent, CancellationToken ct)
    {
        return PublishAsync(createdEvent.Id, EventChangeMessage.Serialize(createdEvent),
            EventChangeMessage.CreatedRoutingKey, ct);
    }

    /// <inheritdoc />
    public Task PublishUpdatedAsync(Event updatedEvent, CancellationToken ct)
    {
        return PublishAsync(updatedEvent.Id, EventChangeMessage.Serialize(updatedEvent),
            EventChangeMessage.UpdatedRoutingKey, ct);
    }

    /// <inheritdoc />
    public Task PublishDeletedAsync(Guid eventId, CancellationToken ct)
    {
        return PublishAsync(eventId, EventChangeMessage.SerializeDeleted(eventId),
            EventChangeMessage.DeletedRoutingKey, ct);
    }

    private async Task PublishAsync(Guid eventId, byte[] body, string routingKey, CancellationToken ct)
    {
        BasicProperties properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await _lock.WaitAsync(ct);
        try
        {
            IChannel channel = await GetChannelAsync(ct);
            await channel.BasicPublishAsync(_options.EventChangesExchange, routingKey,
                mandatory: false, properties, body, ct);
            logger.LogInformation("Published {RoutingKey} for event {EventId} to {Exchange}",
                routingKey, eventId, _options.EventChangesExchange);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            // Throw away the channel, so the next publish starts over with a new one
            await CloseAsync();
            logger.LogError(e,
                "Could not publish {RoutingKey} for event {EventId}; ingestion-server gets it at its next start",
                routingKey, eventId);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Opens the connection and channel the first time and declares the exchange.</summary>
    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        ConnectionFactory factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.Username,
            Password = _options.Password,
            ClientProvidedName = "processing-server-publisher",
            // Publishing happens inside an HTTP request, so give up quickly when RabbitMQ is down
            RequestedConnectionTimeout = ConnectTimeout
        };

        _connection ??= await factory.CreateConnectionAsync(ct);
        _channel = await _connection.CreateChannelAsync(cancellationToken: ct);

        // Same arguments as ingestion-server's TopicExchange, otherwise RabbitMQ rejects with PRECONDITION_FAILED
        await _channel.ExchangeDeclareAsync(_options.EventChangesExchange, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: ct);
        return _channel;
    }

    private async Task CloseAsync()
    {
        try
        {
            if (_channel != null)
                await _channel.DisposeAsync();
            if (_connection != null)
                await _connection.DisposeAsync();
        }
        catch (Exception e)
        {
            logger.LogDebug(e, "Ignored an error while closing the RabbitMQ connection");
        }

        _channel = null;
        _connection = null;
    }

    /// <summary>Closes the RabbitMQ connection.</summary>
    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _lock.Dispose();
    }
}
