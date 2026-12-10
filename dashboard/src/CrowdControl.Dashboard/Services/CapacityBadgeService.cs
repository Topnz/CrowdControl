using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Listens to the heatmap feed while the organizer is signed in and keeps
/// <see cref="CapacityBadges"/> up to date, so the sidebar can show for every running event how
/// many zones are nearly full or over capacity (ID-27), whichever page is open. It starts the
/// feed; <see cref="MapService"/> starts the same feed again on Active Event, which does nothing
/// when it runs already.
/// <para>
/// When the session ends (signed out, ID-32, or no longer accepted by the Api), it stops the feed
/// and forgets the circles, so nothing live reaches the page after sign-out; the sidebar starts it
/// again after the next sign-in. Scoped, which in WebAssembly lives as long as the page is open.
/// </para>
/// </summary>
public sealed class CapacityBadgeService : IDisposable
{
    private readonly IHeatmapFeed _feed;
    private readonly SessionStore _sessions;
    private readonly CapacityBadges _badges = new CapacityBadges();
    private Task? _started;

    /// <summary>Creates the service, which follows the live feed while someone is signed in.</summary>
    public CapacityBadgeService(IHeatmapFeed feed, SessionStore sessions)
    {
        _feed = feed;
        _sessions = sessions;
        _sessions.Cleared += StopAsync;
    }

    /// <summary>Raised when a circle changes for some event.</summary>
    public event Action? Changed;

    /// <summary>Starts listening; later calls return the same task until the feed is stopped.</summary>
    public Task StartAsync()
    {
        if (_started is null)
        {
            _feed.SnapshotReceived += OnSnapshotAsync;
            _started = _feed.StartAsync();
        }

        return _started;
    }

    /// <summary>The event's counts from its latest snapshot.</summary>
    public ZoneWarnings For(EventDto e) => _badges.For(e);

    private async Task StopAsync()
    {
        if (_started is null)
        {
            return;
        }

        _started = null;
        _feed.SnapshotReceived -= OnSnapshotAsync;
        _badges.Clear();
        await _feed.StopAsync();
        Changed?.Invoke();
    }

    private Task OnSnapshotAsync(HeatmapSnapshotDto snapshot)
    {
        if (_badges.Update(snapshot))
        {
            Changed?.Invoke();
        }

        return Task.CompletedTask;
    }

    /// <summary>Stops listening to the feed and the session.</summary>
    public void Dispose()
    {
        _sessions.Cleared -= StopAsync;
        _feed.SnapshotReceived -= OnSnapshotAsync;
    }
}
