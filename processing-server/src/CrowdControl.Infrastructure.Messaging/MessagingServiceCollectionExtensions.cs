using CrowdControl.Application.ManageEvent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Infrastructure.Messaging;

/// <summary>Registers RabbitMQ messaging (AddRabbitMqMessaging).</summary>
public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Registers the position consumer and the event-change publisher with the "RabbitMq" section.
    /// </summary>
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.AddHostedService<RabbitMqPositionConsumer>();
        services.AddSingleton<IEventChangePublisher, RabbitMqEventChangePublisher>();

        return services;
    }

    /// <summary>
    /// Messaging without RabbitMQ (Offline and the integration tests): event changes are only
    /// logged, and no positions are received.
    /// </summary>
    public static IServiceCollection AddFakeMessaging(this IServiceCollection services)
    {
        services.AddSingleton<IEventChangePublisher, LoggingEventChangePublisher>();

        return services;
    }
}
