using CrowdControl.Dashboard.Core.Ports;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Dashboard.Adapters;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the heatmap feed. <paramref name="useFake"/> is asked when the feed is first
    /// resolved: true gives random data without the Api, false the real feed via SignalR.
    /// </summary>
    public static IServiceCollection AddHeatmapFeed(this IServiceCollection services, ApiAddress api, Func<IServiceProvider, bool> useFake)
    {
        services.AddSingleton(api);
        services.AddScoped<IHeatmapFeed>(serviceProvider => useFake(serviceProvider) ? new FakeHeatmapFeed() : new SignalRHeatmapFeed(api));
        return services;
    }

    /// <summary>
    /// Registers the access to events and zones (ID-25). <paramref name="useFake"/> works as in
    /// <see cref="AddHeatmapFeed"/>: true gives an in-memory demo event without the Api, false the
    /// real Api over HTTP. Scoped, which in WebAssembly lives as long as the page is open, so
    /// zones added to the fake stay until the page is reloaded. Needs an HttpClient registered.
    /// </summary>
    public static IServiceCollection AddEventsApi(this IServiceCollection services, ApiAddress api, Func<IServiceProvider, bool> useFake)
    {
        services.AddScoped<IEventsApi>(serviceProvider => useFake(serviceProvider)
            ? new FakeEventsApi()
            : new HttpEventsApi(api, serviceProvider.GetRequiredService<HttpClient>()));
        return services;
    }
}
