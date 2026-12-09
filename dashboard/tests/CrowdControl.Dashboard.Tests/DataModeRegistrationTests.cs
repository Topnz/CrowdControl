using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The data sources follow <see cref="CurrentDataMode"/>, set once at startup. Before, each was
/// chosen from the page's address when first used, and ?feed=fake was lost after the first click.
/// </summary>
public class DataModeRegistrationTests
{
    [Theory]
    [InlineData(DataMode.Real, typeof(SignalRHeatmapFeed), typeof(HttpEventsApi), typeof(UnavailableHistoryApi))]
    [InlineData(DataMode.SimulatedPositions, typeof(SimulatedHeatmapFeed), typeof(HttpEventsApi), typeof(UnavailableHistoryApi))]
    [InlineData(DataMode.AllFake, typeof(FakeHeatmapFeed), typeof(FakeEventsApi), typeof(FakeHistoryApi))]
    public async Task EachMode_GivesItsDataSources(DataMode mode, Type feed, Type events, Type history)
    {
        // await using: the heatmap feeds are only IAsyncDisposable
        await using ServiceProvider services = Services(mode);
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        Assert.IsType(feed, scope.ServiceProvider.GetRequiredService<IHeatmapFeed>());
        Assert.IsType(events, scope.ServiceProvider.GetRequiredService<IEventsApi>());
        Assert.IsType(history, scope.ServiceProvider.GetRequiredService<IHistoryApi>());
    }

    // The sidebar resolves the events Api at startup and Active Event the feed later, after
    // navigating; both must use the same mode
    [Fact]
    public async Task SourcesResolvedLater_UseTheModeFromStartup()
    {
        await using ServiceProvider services = Services(DataMode.AllFake);
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        Assert.IsType<FakeEventsApi>(scope.ServiceProvider.GetRequiredService<IEventsApi>());
        Assert.IsType<FakeHeatmapFeed>(scope.ServiceProvider.GetRequiredService<IHeatmapFeed>());
        Assert.IsType<FakeHistoryApi>(scope.ServiceProvider.GetRequiredService<IHistoryApi>());
    }

    [Fact]
    public async Task CurrentDataMode_IsOneSharedInstance()
    {
        await using ServiceProvider services = Services(DataMode.SimulatedPositions);
        await using AsyncServiceScope first = services.CreateAsyncScope();
        await using AsyncServiceScope second = services.CreateAsyncScope();

        Assert.Same(first.ServiceProvider.GetRequiredService<CurrentDataMode>(),
            second.ServiceProvider.GetRequiredService<CurrentDataMode>());
    }

    private static ServiceProvider Services(DataMode mode)
    {
        ApiAddress api = ApiAddress.From("http://localhost:5262", new Uri("http://localhost:5111/"));
        ServiceCollection services = new ServiceCollection();
        services.AddScoped(_ => new HttpClient { BaseAddress = api.BaseUrl });
        services.AddDataMode();
        services.AddHeatmapFeed(api);
        services.AddEventsApi(api);
        services.AddAuthApi(api);
        services.AddHistoryApi();
        // The real feed sends the session's token (ID-19); no one is signed in here
        services.AddScoped<ITokenSource>(_ => new NoToken());
        ServiceProvider provider = services.BuildServiceProvider();
        // As Program.cs does right after Build(), before any page resolves a source
        provider.GetRequiredService<CurrentDataMode>().Mode = mode;
        return provider;
    }

    private sealed class NoToken : ITokenSource
    {
        public Task<string?> GetTokenAsync() => Task.FromResult<string?>(null);
    }
}
