using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Listens to the heatmap feed for the whole visit and keeps <see cref="CapacityBadges"/> up to
/// date, so the sidebar can show for every running event how many zones are nearly full or over
/// capacity (ID-27), whichever page is open. It starts the feed; <see cref="MapService"/> starts
/// the same feed again on Active Event, which does nothing when it runs already.
/// Scoped, which in WebAssembly lives as long as the page is open.
/// </summary>
public sealed class CapacityBadgeService : IDisposable
{
    private readonly IHeatmapFeed _feed;
    private readonly CapacityBadges _badges = new CapacityBadges();
    private Task? _started;

    public CapacityBadgeService(IHeatmapFeed feed)
    {
        _feed = feed;
    }

    /// <summary>Raised when a circle changes for some event.</summary>
    public event Action? Changed;

    /// <summary>Starts listening the first time; later calls return the same task.</summary>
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

    private Task OnSnapshotAsync(HeatmapSnapshotDto snapshot)
    {
        if (_badges.Update(snapshot))
        {
            Changed?.Invoke();
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _feed.SnapshotReceived -= OnSnapshotAsync;
    }
}
