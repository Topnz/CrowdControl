using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// The events split into Active Events and Past Events (ID-24, <see cref="EventLists"/>), shared
/// by the sidebar and Home, so they show the same and the Api is asked once.
/// <list type="bullet">
/// <item>Loaded on <see cref="StartAsync"/> and again after every navigation, so an event created
/// or edited on another page shows up without a reload.</item>
/// <item>Split again at the next start or end time, so a running event moves to Past Events
/// exactly when it ends.</item>
/// </list>
/// Scoped, which in WebAssembly lives as long as the page is open. Components listen to
/// <see cref="Changed"/> and render again.
/// </summary>
public sealed class EventListService : IDisposable
{
    // setTimeout, which Task.Delay uses in the browser, cannot wait longer than about 24.8 days,
    // so a change further away is waited for one day at a time
    private static readonly TimeSpan MaxWait = TimeSpan.FromDays(1);

    private readonly IEventsApi _eventsApi;
    private readonly NavigationManager _navigation;
    private readonly CancellationTokenSource _disposed = new CancellationTokenSource();
    private CancellationTokenSource? _nextChange;
    private IReadOnlyList<EventDto> _events = [];
    private Task? _started;

    /// <summary>Creates the service, which reloads the lists after every navigation.</summary>
    public EventListService(IEventsApi eventsApi, NavigationManager navigation)
    {
        _eventsApi = eventsApi;
        _navigation = navigation;
    }

    /// <summary>The lists, or null until they have been loaded once.</summary>
    public EventLists? Lists { get; private set; }

    /// <summary>True when the last load failed (the Api is down); <see cref="Lists"/> keeps the last good lists.</summary>
    public bool LoadFailed { get; private set; }

    /// <summary>Raised when <see cref="Lists"/> or <see cref="LoadFailed"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Loads the lists the first time; later calls wait for the same first load.</summary>
    public Task StartAsync()
    {
        if (_started is null)
        {
            _navigation.LocationChanged += OnLocationChanged;
            _started = LoadAsync();
        }

        return _started;
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _events = await _eventsApi.GetEventsAsync(_disposed.Token);
            LoadFailed = false;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            // The Api is down or answered something unreadable; the last good lists are kept
            LoadFailed = true;
            Changed?.Invoke();
            return;
        }

        Split();
    }

    private void Split()
    {
        Lists = EventLists.Split(_events, DateTime.UtcNow);
        WaitForNextChange(Lists.NextChange());
        Changed?.Invoke();
    }

    private void WaitForNextChange(DateTime? next)
    {
        _nextChange?.Cancel();
        _nextChange?.Dispose();
        _nextChange = null;

        if (next is null)
        {
            return;
        }

        TimeSpan wait = next.Value - DateTime.UtcNow;
        wait = wait < TimeSpan.Zero ? TimeSpan.Zero : wait > MaxWait ? MaxWait : wait;
        _nextChange = CancellationTokenSource.CreateLinkedTokenSource(_disposed.Token);
        _ = SplitAfterAsync(wait, _nextChange.Token);
    }

    private async Task SplitAfterAsync(TimeSpan wait, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(wait, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Split();
    }

    /// <summary>Stops listening to navigation and the end-time timer.</summary>
    public void Dispose()
    {
        _navigation.LocationChanged -= OnLocationChanged;
        _disposed.Cancel();
        _disposed.Dispose();
        _nextChange?.Dispose();
    }
}
