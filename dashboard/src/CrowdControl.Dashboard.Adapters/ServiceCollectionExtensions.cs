using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Registers the dashboard's adapters: the real ones, or the fakes for the chosen data mode.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CurrentDataMode"/>, which the data sources below are chosen by. Set its
    /// mode before the first page resolves them (Program.cs does it right after Build()).
    /// </summary>
    public static IServiceCollection AddDataMode(this IServiceCollection services)
    {
        services.AddSingleton<CurrentDataMode>();
        return services;
    }

    /// <summary>
    /// Registers the heatmap feed: the real feed via SignalR in <see cref="DataMode.Real"/>,
    /// participants simulated in every running event (areas and zones from the Api) in
    /// <see cref="DataMode.SimulatedPositions"/>, and the fake events' demo event in
    /// <see cref="DataMode.AllFake"/> (ID-26). Needs <see cref="AddEventsApi"/> and
    /// <see cref="AddDataMode"/>.
    /// </summary>
    public static IServiceCollection AddHeatmapFeed(this IServiceCollection services, ApiAddress api)
    {
        services.AddSingleton(api);
        services.AddScoped<IHeatmapFeed>(serviceProvider => Mode(serviceProvider) switch
        {
            DataMode.SimulatedPositions => new SimulatedHeatmapFeed(serviceProvider.GetRequiredService<IEventsApi>()),
            DataMode.AllFake => new FakeHeatmapFeed(serviceProvider.GetRequiredService<IEventsApi>()),
            _ => new SignalRHeatmapFeed(api, serviceProvider.GetRequiredService<ITokenSource>())
        });
        return services;
    }

    /// <summary>
    /// Registers the access to events and zones (ID-25): the real Api over HTTP, or in
    /// <see cref="DataMode.AllFake"/> an in-memory demo event without the Api. Scoped, which in
    /// WebAssembly lives as long as the page is open, so zones added to the fake stay until the
    /// page is reloaded. Needs an HttpClient and <see cref="AddDataMode"/>.
    /// </summary>
    public static IServiceCollection AddEventsApi(this IServiceCollection services, ApiAddress api)
    {
        services.AddScoped<IEventsApi>(serviceProvider => DataModes.UsesApi(Mode(serviceProvider))
            ? new HttpEventsApi(api, serviceProvider.GetRequiredService<HttpClient>())
            : new FakeEventsApi());
        return services;
    }

    /// <summary>
    /// Registers IAuthApi: HttpAuthApi when the data mode uses the Api, otherwise FakeAuthApi.
    /// </summary>
    public static IServiceCollection AddAuthApi(this IServiceCollection services, ApiAddress api)
    {
        services.AddScoped<IAuthApi>(serviceProvider => DataModes.UsesApi(Mode(serviceProvider))
            ? new HttpAuthApi(api, serviceProvider.GetRequiredService<HttpClient>())
            : new FakeAuthApi());
        return services;
    }

    /// <summary>
    /// Registers the access to an event's history (ID-37): the real Api over HTTP, or in
    /// <see cref="DataMode.AllFake"/> made-up history for the fake events. Needs an HttpClient,
    /// <see cref="AddEventsApi"/> and <see cref="AddDataMode"/>.
    /// </summary>
    public static IServiceCollection AddHistoryApi(this IServiceCollection services, ApiAddress api)
    {
        services.AddScoped<IHistoryApi>(serviceProvider => DataModes.UsesApi(Mode(serviceProvider))
            ? new HttpHistoryApi(api, serviceProvider.GetRequiredService<HttpClient>())
            : new FakeHistoryApi(serviceProvider.GetRequiredService<IEventsApi>()));
        return services;
    }

    private static DataMode Mode(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<CurrentDataMode>().Mode;
}
