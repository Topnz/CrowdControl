using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests;

public class ReceivePositionServiceTests
{
    private readonly LiveEventMonitor _liveMonitor = new LiveEventMonitor();
    private readonly ReceivePositionService _service;
    private readonly Event _runningEvent;

    public ReceivePositionServiceTests()
    {
        _service = new ReceivePositionService(_liveMonitor);
        _runningEvent = new Event("Test", DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1), 10,
            AroundPosition());
        _runningEvent.AssignId(Guid.NewGuid());
        _liveMonitor.EventChanged(_runningEvent);
    }

    [Fact]
    public async Task HandleAsync_AccuracyAtThreshold_IsCountedLive()
    {
        await _service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters), CancellationToken.None);

        HeatmapSnapshot snapshot = Assert.Single(_liveMonitor.TakeSnapshots(DateTime.UtcNow));
        GridCell cell = Assert.Single(snapshot.Cells);
        Assert.Equal(1, cell.Count);
    }

    [Fact]
    public async Task HandleAsync_AccuracyAboveThreshold_IsNotCountedLive()
    {
        await _service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters + 0.1), CancellationToken.None);

        HeatmapSnapshot snapshot = Assert.Single(_liveMonitor.TakeSnapshots(DateTime.UtcNow));
        Assert.Empty(snapshot.Cells);
    }

    // History stores these counts (ID-37), so they decide the zone by the position, not by zoneIds
    [Fact]
    public async Task HandleAsync_AccuracyAtThreshold_CountsParticipantByItsPositionNotZoneIds()
    {
        // A zone around the position; zoneIds in the message is left empty on purpose
        Zone zone = new Zone(Guid.NewGuid(), "Omkring", AroundPosition());
        _runningEvent.AddZone(zone);
        _liveMonitor.EventChanged(_runningEvent);

        await _service.HandleAsync(CreatePosition(10), CancellationToken.None);

        LiveCounts counts = Assert.Single(_liveMonitor.CountRunningEvents(DateTime.UtcNow));
        Assert.Equal(_runningEvent.Id, counts.Event.Id);
        Assert.Equal(1, counts.ParticipantCount);
        Assert.Equal(new ZoneLiveCount(zone.Id, 1), Assert.Single(counts.Zones));
    }

    [Fact]
    public async Task HandleAsync_AccuracyAboveThreshold_IsNotCountedAsParticipant()
    {
        await _service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters + 0.1), CancellationToken.None);

        Assert.Equal(0, Assert.Single(_liveMonitor.CountRunningEvents(DateTime.UtcNow)).ParticipantCount);
    }

    /// <summary>A position in Copenhagen, in the running event, with the given accuracy in metres.</summary>
    private PositionReceived CreatePosition(double accuracy) =>
        new PositionReceived(Guid.NewGuid(), _runningEvent.Id, [], 55.6761, 12.5683, accuracy, DateTimeOffset.UtcNow);

    private static Boundary AroundPosition() => new Boundary(
    [
        new GeoPoint { Latitude = 55.67, Longitude = 12.56 },
        new GeoPoint { Latitude = 55.67, Longitude = 12.57 },
        new GeoPoint { Latitude = 55.68, Longitude = 12.57 },
        new GeoPoint { Latitude = 55.68, Longitude = 12.56 }
    ]);
}
