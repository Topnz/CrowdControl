using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.Tests.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.MonitorEvent;

/// <summary>
/// LiveOverviewService gives the live monitor the events it needs from main-db (ID-26), e.g.
/// after an Api restart, when positions arrive before anything has told the monitor about the event.
/// </summary>
public class LiveOverviewServiceTests
{
    private readonly LiveEventMonitor _monitor = new LiveEventMonitor();
    private readonly FakeEventRepository _events = new FakeEventRepository();
    private readonly LiveOverviewService _service;

    public LiveOverviewServiceTests()
    {
        _service = new LiveOverviewService(_monitor, _events);
    }

    [Fact]
    public async Task TakeSnapshotsAsync_PositionsForAStoredEventTheMonitorDoesNotKnow_LoadsItWithItsZones()
    {
        Event stored = await SaveRunningEventAsync();
        stored.AddZone(new Zone(Guid.NewGuid(), "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005)));
        _monitor.Add(stored.Id, Guid.NewGuid(), Point(55.002, 12.002), DateTime.UtcNow);

        IReadOnlyList<HeatmapSnapshot> snapshots = await _service.TakeSnapshotsAsync(DateTime.UtcNow, CancellationToken.None);

        ZoneCount zone = Assert.Single(Assert.Single(snapshots).Zones);
        Assert.Equal(1, zone.Count);
    }

    [Fact]
    public async Task TakeSnapshotsAsync_EventNotInMainDb_IsIgnored()
    {
        Guid unknownEventId = Guid.NewGuid();
        _monitor.Add(unknownEventId, Guid.NewGuid(), Point(55.002, 12.002), DateTime.UtcNow);

        IReadOnlyList<HeatmapSnapshot> snapshots = await _service.TakeSnapshotsAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Empty(snapshots);
        Assert.Empty(_monitor.EventIdsWithoutEvent());
    }

    // So a running event shows its zones with 0 participants before the first position arrives
    [Fact]
    public async Task LoadActiveEventsAsync_RunningEvent_GivesASnapshotWithoutPositions()
    {
        Event stored = await SaveRunningEventAsync();
        stored.AddZone(new Zone(Guid.NewGuid(), "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005)));

        await _service.LoadActiveEventsAsync(DateTime.UtcNow, CancellationToken.None);
        IReadOnlyList<HeatmapSnapshot> snapshots = await _service.TakeSnapshotsAsync(DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(0, Assert.Single(Assert.Single(snapshots).Zones).Count);
    }

    private async Task<Event> SaveRunningEventAsync()
    {
        Event running = new Event("Roskilde", DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1), 10,
            Rectangle(55.000, 55.010, 12.000, 12.010));
        await _events.SaveAsync(running, CancellationToken.None);
        return running;
    }

    private static GeoPoint Point(double latitude, double longitude) =>
        new GeoPoint { Latitude = latitude, Longitude = longitude };

    private static Boundary Rectangle(double south, double north, double west, double east) => new Boundary(
    [
        Point(south, west),
        Point(south, east),
        Point(north, east),
        Point(north, west)
    ]);
}
