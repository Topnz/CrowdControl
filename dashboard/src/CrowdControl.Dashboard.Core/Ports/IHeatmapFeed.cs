using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// Live heatmap snapshots for the dashboard. The UI depends on this port only, so the data can
/// come from processing-server via SignalR or from a fake when running offline.
/// </summary>
public interface IHeatmapFeed : IAsyncDisposable
{
    /// <summary>Raised for every new snapshot. Handlers are awaited, so they can call JS interop.</summary>
    event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    /// <summary>
    /// Starts delivering snapshots. Does not fail when the source cannot be reached: the feed
    /// keeps trying, and <see cref="IsConnected"/> is false meanwhile.
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops delivering snapshots and closes the connection to the source, e.g. when the organizer
    /// signs out (ID-32). <see cref="StartAsync"/> starts the feed again afterwards. Does nothing
    /// when it is not running.
    /// </summary>
    Task StopAsync();

    /// <summary>
    /// False while the live source cannot be reached (e.g. the Api is down), so the page can say
    /// so instead of "Live". Always true for made-up data.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Tells the feed which event the page shows. Only a feed that makes up data for that event
    /// (simulated positions) needs it; the others send what they have and ignore it.
    /// </summary>
    void Follow(Guid eventId)
    {
    }
}
