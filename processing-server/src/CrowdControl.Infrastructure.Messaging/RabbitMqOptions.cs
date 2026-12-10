namespace CrowdControl.Infrastructure.Messaging;

/// <summary>The "RabbitMq" section in appsettings.json.</summary>
public class RabbitMqOptions
{
    /// <summary>The RabbitMQ host.</summary>
    public string Host { get; set; } = "localhost";
    /// <summary>The RabbitMQ port.</summary>
    public int Port { get; set; } = 5672;
    /// <summary>The RabbitMQ username (development default).</summary>
    public string Username { get; set; } = "guest";
    /// <summary>The RabbitMQ password (development default).</summary>
    public string Password { get; set; } = "guest";

    /// <summary>Must match crowdcontrol.rabbitmq.positions-queue in ingestion-server.</summary>
    public string PositionsQueue { get; set; } = "positions";

    /// <summary>
    /// Topic exchange for EventCreated/EventUpdated (C# -> Java, ID-23). Must match
    /// crowdcontrol.rabbitmq.event-changes-exchange in ingestion-server.
    /// </summary>
    public string EventChangesExchange { get; set; } = "event-changes";
}
