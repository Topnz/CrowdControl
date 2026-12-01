using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests;

public class ReceivePositionServiceTests
{
    [Fact]
    public async Task HandleAsync_AccuracyAtThreshold_IsCounted()
    {
        GridAggregator aggregator = new GridAggregator("Test");
        ReceivePositionService service = new ReceivePositionService(aggregator, new ParticipantCounter());

        await service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters), CancellationToken.None);

        GridCell cell = Assert.Single(aggregator.GetSnapshot().Cells);
        Assert.Equal(1, cell.Count);
    }

    [Fact]
    public async Task HandleAsync_AccuracyAboveThreshold_IsNotCounted()
    {
        GridAggregator aggregator = new GridAggregator("Test");
        ReceivePositionService service = new ReceivePositionService(aggregator, new ParticipantCounter());

        await service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters + 0.1), CancellationToken.None);

        Assert.Empty(aggregator.GetSnapshot().Cells);
    }

    [Fact]
    public async Task HandleAsync_AccuracyAtThreshold_CountsParticipantByItsPositionNotZoneIds()
    {
        ParticipantCounter counter = new ParticipantCounter();
        ReceivePositionService service = new ReceivePositionService(new GridAggregator("Test"), counter);
        Guid eventId = Guid.NewGuid();
        // A zone around the position; zoneIds in the message is left empty on purpose
        Boundary zoneAroundPosition = new Boundary(
        [
            new GeoPoint { Latitude = 55.67, Longitude = 12.56 },
            new GeoPoint { Latitude = 55.67, Longitude = 12.57 },
            new GeoPoint { Latitude = 55.68, Longitude = 12.57 },
            new GeoPoint { Latitude = 55.68, Longitude = 12.56 }
        ]);

        await service.HandleAsync(CreatePosition(10, eventId, []), CancellationToken.None);

        EventWindow window = Assert.Single(counter.TakeWindow());
        Assert.Equal(eventId, window.EventId);
        Assert.Equal(1, window.ParticipantCount);
        Assert.Equal(1, window.CountInside(zoneAroundPosition));
    }

    [Fact]
    public async Task HandleAsync_AccuracyAboveThreshold_IsNotCountedAsParticipant()
    {
        ParticipantCounter counter = new ParticipantCounter();
        ReceivePositionService service = new ReceivePositionService(new GridAggregator("Test"), counter);

        await service.HandleAsync(CreatePosition(ReceivePositionService.MaxAccuracyMeters + 0.1), CancellationToken.None);

        Assert.Empty(counter.TakeWindow());
    }

    private static PositionReceived CreatePosition(double accuracy, Guid eventId, IReadOnlyList<Guid> zoneIds) =>
        new PositionReceived(Guid.NewGuid(), eventId, zoneIds, 55.6761, 12.5683, accuracy, DateTimeOffset.UtcNow);

    /// <summary>A position in Copenhagen with the given accuracy in metres.</summary>
    private static PositionReceived CreatePosition(double accuracy) =>
        new PositionReceived(
            Guid.NewGuid(),
            Guid.NewGuid(),
            [],
            55.6761,
            12.5683,
            accuracy,
            DateTimeOffset.UtcNow);
}
