using System.Text.Json;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;

namespace CrowdControl.Api.IntegrationTests.Messaging;

/// <summary>
/// <see cref="RabbitMqEventChangePublisher"/> against a real RabbitMQ (ID-23, §9.8): each change arrives on the
/// event-changes exchange with its routing key, as ingestion-server's queue (event.*) receives it.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class RabbitMqEventChangePublisherTests(RabbitMqFixture rabbit) : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);

    private readonly RabbitMqOptions _options = rabbit.Options();
    private IConnection _connection = null!;
    private IChannel _channel = null!;
    private string _queue = "";
    private RabbitMqEventChangePublisher _publisher = null!;

    // A queue bound like ingestion's ingestion.event-changes, so the test sees what ingestion would receive
    public async Task InitializeAsync()
    {
        _connection = await rabbit.ConnectAsync();
        _channel = await _connection.CreateChannelAsync();
        await _channel.ExchangeDeclareAsync(_options.EventChangesExchange, ExchangeType.Topic, durable: true, autoDelete: false);
        _queue = (await _channel.QueueDeclareAsync()).QueueName;
        await _channel.QueueBindAsync(_queue, _options.EventChangesExchange, "event.*");
        _publisher = new RabbitMqEventChangePublisher(Microsoft.Extensions.Options.Options.Create(_options),
            NullLogger<RabbitMqEventChangePublisher>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _publisher.DisposeAsync();
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task PublishCreatedAsync_ArrivesAsEventCreatedWithTheWholeEvent()
    {
        Event created = SavedEvent("Roskilde");

        await _publisher.PublishCreatedAsync(created, CancellationToken.None);

        BasicGetResult message = await NextMessageAsync();
        Assert.Equal("event.created", message.RoutingKey);
        Assert.Equal("application/json", message.BasicProperties.ContentType);
        Assert.Equal(DeliveryModes.Persistent, message.BasicProperties.DeliveryMode);
        JsonElement body = JsonDocument.Parse(message.Body).RootElement;
        Assert.Equal(created.Id, body.GetProperty("eventId").GetGuid());
        Assert.Equal("Roskilde", body.GetProperty("name").GetString());
        Assert.Equal(4, body.GetProperty("area").GetArrayLength());
    }

    [Fact]
    public async Task PublishDeletedAsync_ArrivesAsEventDeletedWithOnlyTheId()
    {
        Guid eventId = Guid.NewGuid();

        await _publisher.PublishDeletedAsync(eventId, CancellationToken.None);

        BasicGetResult message = await NextMessageAsync();
        Assert.Equal("event.deleted", message.RoutingKey);
        JsonElement body = JsonDocument.Parse(message.Body).RootElement;
        Assert.Equal(eventId, body.GetProperty("eventId").GetGuid());
        Assert.Single(body.EnumerateObject());
    }

    // Several changes in a row use the same channel and arrive in the order they were made
    [Fact]
    public async Task ManyChanges_ArriveInOrder()
    {
        Event changed = SavedEvent("Roskilde");

        await _publisher.PublishCreatedAsync(changed, CancellationToken.None);
        await _publisher.PublishUpdatedAsync(changed, CancellationToken.None);
        await _publisher.PublishUpdatedAsync(changed, CancellationToken.None);
        await _publisher.PublishDeletedAsync(changed.Id, CancellationToken.None);

        List<string> keys = new();
        for (int i = 0; i < 4; i++)
        {
            keys.Add((await NextMessageAsync()).RoutingKey);
        }
        Assert.Equal(["event.created", "event.updated", "event.updated", "event.deleted"], keys);
    }

    // §9.8: RabbitMQ down must not fail the organizer's request; it is logged, and ingestion catches up at its next start
    [Fact]
    public async Task RabbitMqUnreachable_DoesNotThrow()
    {
        RabbitMqOptions unreachable = rabbit.Options();
        unreachable.Port = 1;
        await using RabbitMqEventChangePublisher publisher = new(Microsoft.Extensions.Options.Options.Create(unreachable),
            NullLogger<RabbitMqEventChangePublisher>.Instance);

        await publisher.PublishCreatedAsync(SavedEvent("Roskilde"), CancellationToken.None);
    }

    /// <summary>The next message on the test's queue, or a failed test after 10 seconds.</summary>
    private async Task<BasicGetResult> NextMessageAsync()
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            BasicGetResult? message = await _channel.BasicGetAsync(_queue, autoAck: true);
            if (message is not null)
            {
                return message;
            }
            await Task.Delay(50);
        }
        throw new TimeoutException("No message arrived on the event-changes exchange");
    }

    private static Event SavedEvent(string name)
    {
        Event saved = new(name, Start, Start.AddHours(12), 10, new Boundary(new List<GeoPoint>
        {
            new() { Latitude = 55.61, Longitude = 12.08 },
            new() { Latitude = 55.61, Longitude = 12.10 },
            new() { Latitude = 55.63, Longitude = 12.10 },
            new() { Latitude = 55.63, Longitude = 12.08 }
        }));
        saved.AssignId(Guid.NewGuid());
        return saved;
    }
}
