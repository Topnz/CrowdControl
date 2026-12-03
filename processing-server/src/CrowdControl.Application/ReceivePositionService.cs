using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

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

    private readonly LiveEventMonitor _liveMonitor;
    private readonly ParticipantCounter _participantCounter;
    private readonly TimeProvider _time;

    public ReceivePositionService(LiveEventMonitor liveMonitor, ParticipantCounter participantCounter, TimeProvider? time = null)
    {
        _liveMonitor = liveMonitor;
        _participantCounter = participantCounter;
        _time = time ?? TimeProvider.System;
    }

    public Task HandleAsync(PositionReceived position, CancellationToken ct)
    {
        if (position.Accuracy > MaxAccuracyMeters)
            return Task.CompletedTask;

        GeoPoint point = new GeoPoint { Latitude = position.Latitude, Longitude = position.Longitude };

        // Live overview (grid cells and zone counts, ID-17/26). The time of arrival is used, not
        // the phone's timestamp, so a wrong phone clock cannot keep a participant counted.
        _liveMonitor.Add(position.EventId, position.SessionId, point, _time.GetUtcNow().UtcDateTime);

        // History (distinct participants per event and zone, ID-37/38). The zones are looked up
        // in processing-server when the window is recorded; zoneIds is not used (ID-25, decision 9).
        _participantCounter.Add(position.EventId, position.SessionId, point);
        return Task.CompletedTask;
    }
}
