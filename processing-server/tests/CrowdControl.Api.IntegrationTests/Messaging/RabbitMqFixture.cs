using CrowdControl.Infrastructure.Messaging;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;

namespace CrowdControl.Api.IntegrationTests.Messaging;

/// <summary>
/// A real RabbitMQ 4 (as in docker-compose.yml) in a Docker container, shared by the test classes in
/// <see cref="RabbitMqCollection"/>. Each test uses its own queue and exchange names, so they never share messages.
/// </summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:4").Build();

    public async Task InitializeAsync() => await _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>Options for the adapters, pointing at the container, with names of their own.</summary>
    public RabbitMqOptions Options()
    {
        Uri uri = new(_container.GetConnectionString());
        string[] user = uri.UserInfo.Split(':');
        string suffix = Guid.NewGuid().ToString("N");
        return new RabbitMqOptions
        {
            Host = uri.Host,
            Port = uri.Port,
            Username = Uri.UnescapeDataString(user[0]),
            Password = Uri.UnescapeDataString(user[1]),
            PositionsQueue = $"positions-{suffix}",
            EventChangesExchange = $"event-changes-{suffix}"
        };
    }

    /// <summary>A connection of the test's own, to send and read messages next to the adapter.</summary>
    public Task<IConnection> ConnectAsync() =>
        new ConnectionFactory { Uri = new Uri(_container.GetConnectionString()) }.CreateConnectionAsync();
}

/// <summary>The test classes that share one RabbitMQ container.</summary>
[CollectionDefinition(Name)]
public sealed class RabbitMqCollection : ICollectionFixture<RabbitMqFixture>
{
    public const string Name = "RabbitMQ";
}
