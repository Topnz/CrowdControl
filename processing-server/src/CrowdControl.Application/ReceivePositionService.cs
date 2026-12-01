using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;

namespace CrowdControl.Application;

/// <summary>
/// Adds positions from ingestion-server to the heatmap and the zone counts.
/// Imprecise positions are filtered out first (ID-40).
/// </summary>
public class ReceivePositionService : IReceivePositionUseCase
{
    /// <summary>
    /// Positions with an accuracy above this many metres are not counted (ID-40).
    /// At 50 m the uncertainty is about two grid cells (about 22 m each), so a less
    /// precise position could just as well belong to a neighbouring cell or zone.
    /// </summary>
    public const double MaxAccuracyMeters = 50;

    private readonly GridAggregator _aggregator;
    private readonly ParticipantCounter _participantCounter;

    public ReceivePositionService(GridAggregator aggregator, ParticipantCounter participantCounter)
    {
        _aggregator = aggregator;
        _participantCounter = participantCounter;
    }

    public Task HandleAsync(PositionReceived position, CancellationToken ct)
    {
        if (position.Accuracy > MaxAccuracyMeters)
            return Task.CompletedTask;

        // Live heatmap (grid cells, ID-17)
        _aggregator.Add(position.Latitude, position.Longitude);

        // History (distinct participants per event and zone, ID-37/38); uses Java's zone lookup
        _participantCounter.Add(position.EventId, position.SessionId, position.ZoneIds);
        return Task.CompletedTask;
    }
}
