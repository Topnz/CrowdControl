using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests;

public class ReceivePositionServiceTests
{
    private readonly LiveEventMonitor _liveMonitor = new LiveEventMonitor();
    private readonly ParticipantCounter _counter = new ParticipantCounter();
    private readonly ReceivePositionService _service;
    private readonly Event _runningEvent;

    public ReceivePositionServiceTests()
    {
        _service = new ReceivePositionService(_liveMonitor, _counter);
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

    [Fact]
    public async Task HandleAsync_AccuracyAtThreshold_CountsParticipantByItsPositionNotZoneIds()
    {
        // A zone around the position; zoneIds in the message is left empty on purpose
        Boundary zoneAroundPosition = AroundPosition();

        await _service.HandleAsync(CreatePosition(10), CancellationToken.None);

        EventWindow window = Assert.Single(_counter.TakeWindow());
        Assert.Equal(_runningEvent.Id, window.EventId);
        Assert.Equal(1, window.ParticipantCount);
        Assert.Equal(1, window.CountInside(zoneAroundPosition));
    }

    [Fact]
    public async Task HandleAsync_AccuracyAboveThreshold_IsNotCountedAsParticipant()
    {
        await _service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters + 0.1), CancellationToken.None);

        Assert.Empty(_counter.TakeWindow());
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
