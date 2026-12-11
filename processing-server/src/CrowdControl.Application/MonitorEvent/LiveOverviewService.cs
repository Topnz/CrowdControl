using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// Gives <see cref="LiveEventMonitor"/> the events it needs from main-db and takes its
/// snapshots. Called by a hosted service in the Api (ID-17, ID-26). Changes made through the Api
/// reach the monitor directly from EventService, so main-db is only read at startup and for
/// events whose positions arrive before the monitor knows them (e.g. after a restart).
/// </summary>
public class LiveOverviewService
{
    private readonly LiveEventMonitor _monitor;
    private readonly IEventRepository _events;

    /// <summary>Creates the service for the monitor and the events in main-db.</summary>
    public LiveOverviewService(LiveEventMonitor monitor, IEventRepository events)
    {
        _monitor = monitor;
        _events = events;
    }

    /// <summary>
    /// Loads the events that have not ended yet, so a running event shows its zones with 0
    /// participants from the start, before the first position arrives.
    /// </summary>
    public async Task LoadActiveEventsAsync(DateTime nowUtc, CancellationToken ct)
    {
        IReadOnlyList<Event> active = await _events.GetActiveAsync(nowUtc, ct);
        foreach (Event activeEvent in active)
        {
            _monitor.EventChanged(activeEvent);
        }
    }

    /// <summary>
    /// Loads the events that have positions but are unknown to the monitor, then returns one
    /// snapshot per running event. Events that main-db does not have (e.g. ingestion's demo
    /// event) are ignored from then on, as history skips them.
    /// </summary>
    public async Task<IReadOnlyList<HeatmapSnapshot>> TakeSnapshotsAsync(DateTime nowUtc, CancellationToken ct)
    {
        foreach (Guid eventId in _monitor.EventIdsWithoutEvent())
        {
            ct.ThrowIfCancellationRequested();
            Event? storedEvent = await _events.GetEventAsync(eventId);
            if (storedEvent == null)
            {
                _monitor.Ignore(eventId);
            }
            else
            {
                _monitor.EventChanged(storedEvent);
            }
        }

        return _monitor.TakeSnapshots(nowUtc);
    }
}
