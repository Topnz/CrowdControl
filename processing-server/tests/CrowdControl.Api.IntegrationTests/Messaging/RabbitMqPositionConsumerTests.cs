using System.Collections.Concurrent;
using System.Text;
using CrowdControl.Application;
using CrowdControl.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;

namespace CrowdControl.Api.IntegrationTests.Messaging;

/// <summary>
/// <see cref="RabbitMqPositionConsumer"/> against a real RabbitMQ: positions from ingestion-server's queue are
/// handed to IReceivePositionUseCase and acked; messages that break the contract or fail are discarded,
/// and the consumer goes on with the next one.
/// </summary>
[Collection(RabbitMqCollection.Name)]
public sealed class RabbitMqPositionConsumerTests(RabbitMqFixture rabbit) : IAsyncLifetime
{
    private static readonly Guid EventId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly RabbitMqOptions _options = rabbit.Options();
    private readonly RecordingUseCase _useCase = new();
    private IConnection _connection = null!;
    private IChannel _channel = null!;
    private RabbitMqPositionConsumer _consumer = null!;
    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        _connection = await rabbit.ConnectAsync();
        _channel = await _connection.CreateChannelAsync();
        // Same arguments as the consumer and Java's Queue("positions"), so messages wait until it listens
        await _channel.QueueDeclareAsync(_options.PositionsQueue, durable: true, exclusive: false, autoDelete: false);

        _services = new ServiceCollection().AddSingleton<IReceivePositionUseCase>(_useCase).BuildServiceProvider();
        _consumer = new RabbitMqPositionConsumer(Microsoft.Extensions.Options.Options.Create(_options),
            _services.GetRequiredService<IServiceScopeFactory>(), NullLogger<RabbitMqPositionConsumer>.Instance);
        await _consumer.StartAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await _consumer.StopAsync(CancellationToken.None);
        _consumer.Dispose();
        await _services.DisposeAsync();
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task NoMessages_HandsNothingOn()
    {
        await Task.Delay(500);

        Assert.Empty(_useCase.Received);
    }

    [Fact]
    public async Task OnePosition_IsHandedOnAndAcked()
    {
        Guid sessionId = Guid.NewGuid();

        await SendAsync(Position(sessionId));

        await WaitUntilAsync(() => _useCase.Received.Count == 1);
        PositionReceived position = _useCase.Received.Single();
        Assert.Equal((sessionId, EventId, 55.86, 9.85, 8.5), (position.SessionId, position.EventId, position.Latitude, position.Longitude, position.Accuracy));
        await WaitUntilAsync(async () => await _channel.MessageCountAsync(_options.PositionsQueue) == 0);
    }

    // More messages than the prefetch count (50), so the consumer has to ack to get the rest
    [Fact]
    public async Task ManyPositions_AreAllHandedOn()
    {
        for (int i = 0; i < 120; i++)
        {
            await SendAsync(Position(Guid.NewGuid()));
        }

        await WaitUntilAsync(() => _useCase.Received.Count == 120);
    }

    // A message that breaks the contract will never become valid: it is discarded, not requeued forever
    [Fact]
    public async Task MessageThatBreaksTheContract_IsDiscardedAndTheNextOneIsHandled()
    {
        await SendAsync("{ not json");
        await SendAsync("""{"sessionId":"3f2c1a9e-6b7d-4e8f-9a0b-1c2d3e4f5a6b"}""");
        await SendAsync(Position(Guid.NewGuid()));

        await WaitUntilAsync(() => _useCase.Received.Count == 1);
        await WaitUntilAsync(async () => await _channel.MessageCountAsync(_options.PositionsQueue) == 0);
    }

    // A position is only interesting right now, so one that fails is discarded too (no endless retries)
    [Fact]
    public async Task PositionThatFailsToBeHandled_IsDiscardedAndTheNextOneIsHandled()
    {
        _useCase.FailFor = Guid.NewGuid();

        await SendAsync(Position(_useCase.FailFor.Value));
        await SendAsync(Position(Guid.NewGuid()));

        await WaitUntilAsync(() => _useCase.Received.Count == 1);
        await WaitUntilAsync(async () => await _channel.MessageCountAsync(_options.PositionsQueue) == 0);
    }

    private async Task SendAsync(string json)
    {
        BasicProperties properties = new() { ContentType = "application/json" };
        await _channel.BasicPublishAsync("", _options.PositionsQueue, mandatory: false, properties, Encoding.UTF8.GetBytes(json));
    }

    // As ingestion-server's PosData sends it (PositionReceived.v1)
    private static string Position(Guid sessionId) =>
        $$"""{"sessionId":"{{sessionId}}","eventId":"{{EventId}}","zoneIds":[],"latitude":55.86,"longitude":9.85,"accuracy":8.5,"timestamp":"2026-10-24T18:22:18Z"}""";

    private static Task WaitUntilAsync(Func<bool> condition) => WaitUntilAsync(() => Task.FromResult(condition()));

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("The consumer did not handle the messages in time");
            }
            await Task.Delay(50);
        }
    }

    /// <summary>Records the positions it is given; throws for one session ID, as a failing use case would.</summary>
    private sealed class RecordingUseCase : IReceivePositionUseCase
    {
        public ConcurrentQueue<PositionReceived> Received { get; } = new();

        public Guid? FailFor { get; set; }

        public Task HandleAsync(PositionReceived position, CancellationToken ct)
        {
            if (position.SessionId == FailFor)
            {
                throw new InvalidOperationException("The position could not be handled");
            }
            Received.Enqueue(position);
            return Task.CompletedTask;
        }
    }
}
