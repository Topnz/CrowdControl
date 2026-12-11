using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application;

/// <summary>
/// Hands positions from ingestion-server to the live overview, which counts the participants in
/// the event area and in each zone (ID-17, ID-26).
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
    private readonly TimeProvider _time;

    /// <summary>
    /// Creates the service. The time provider is for tests; the system clock is used when it is null.
    /// </summary>
    public ReceivePositionService(LiveEventMonitor liveMonitor, TimeProvider? time = null)
    {
        _liveMonitor = liveMonitor;
        _time = time ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public Task HandleAsync(PositionReceived position, CancellationToken ct)
    {
        if (position.Accuracy > MaxAccuracyMeters)
            return Task.CompletedTask;

        GeoPoint point = new GeoPoint { Latitude = position.Latitude, Longitude = position.Longitude };

        // Live overview (grid cells and zone counts, ID-17/26), whose counts history also stores
        // (ID-37). The time of arrival is used, not the phone's timestamp, so a wrong phone clock
        // cannot keep a participant counted. zoneIds is not used (ID-25, decision 9).
        _liveMonitor.Add(position.EventId, position.SessionId, point, _time.GetUtcNow().UtcDateTime);
        return Task.CompletedTask;
    }
}
