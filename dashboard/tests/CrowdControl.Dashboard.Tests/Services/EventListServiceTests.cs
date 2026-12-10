using CrowdControl.Dashboard.Services;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// The sidebar's lists (ID-24 and ID-38): fetched once when the dashboard opens and again after
/// every navigation; when the Api fails, the last good lists are kept.
/// </summary>
public class EventListServiceTests
{
    private readonly ListEventsApi _api = new ListEventsApi();
    private readonly TestNavigationManager _navigation = new TestNavigationManager();

    [Fact]
    public async Task StartAsync_SplitsTheEventsIntoActiveAndPast()
    {
        DateTime now = DateTime.UtcNow;
        _api.Events =
        [
            TestEvents.Event("Running", now.AddHours(-1), now.AddHours(1)),
            TestEvents.Event("Upcoming", now.AddDays(1), now.AddDays(2)),
            TestEvents.Event("Ended", now.AddDays(-2), now.AddDays(-1))
        ];
        using EventListService service = new EventListService(_api, _navigation);

        await service.StartAsync();

        Assert.False(service.LoadFailed);
        Assert.Equal(["Running", "Upcoming"], service.Lists!.Active.Select(e => e.Name));
        Assert.Equal(["Ended"], service.Lists.Past.Select(e => e.Name));
    }

    [Fact]
    public async Task StartAsync_TwiceFetchesOnce()
    {
        using EventListService service = new EventListService(_api, _navigation);

        await service.StartAsync();
        await service.StartAsync();

        Assert.Equal(1, _api.Calls);
    }

    [Fact]
    public async Task Navigation_FetchesTheListsAgain()
    {
        using EventListService service = new EventListService(_api, _navigation);
        await service.StartAsync();
        TaskCompletionSource changed = new TaskCompletionSource();
        _api.Events = [TestEvents.Event("New", DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(2))];
        service.Changed += () => changed.TrySetResult();

        _navigation.NavigateTo("events/new");
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(2, _api.Calls);
        Assert.Equal(["New"], service.Lists!.Active.Select(e => e.Name));
    }

    [Fact]
    public async Task ApiFails_SetsLoadFailedAndKeepsTheLastLists()
    {
        _api.Events = [TestEvents.Event("Running", DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1))];
        using EventListService service = new EventListService(_api, _navigation);
        await service.StartAsync();
        TaskCompletionSource changed = new TaskCompletionSource();
        service.Changed += () => changed.TrySetResult();
        _api.Fail = true;

        _navigation.NavigateTo("settings");
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(service.LoadFailed);
        Assert.Equal(["Running"], service.Lists!.Active.Select(e => e.Name));
    }
}
