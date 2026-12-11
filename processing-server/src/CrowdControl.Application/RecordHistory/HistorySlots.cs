using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// The moments at which an event's counts are stored (ID-37): the event's start time plus a whole
/// number of send intervals, so the History page can list them per hour. Remembers, per event, the
/// last moment stored since the Api started, so each moment is stored once. A singleton: the
/// recorder's service is created anew for every tick.
/// </summary>
public class HistorySlots
{
    private readonly object _lock = new object();
    private readonly Dictionary<Guid, DateTime> _lastStored = new Dictionary<Guid, DateTime>();
    private DateTime? _firstTick;

    /// <summary>The latest moment at or before <paramref name="nowUtc"/> for the event.</summary>
    public static DateTime SlotAt(Event recordedEvent, DateTime nowUtc)
    {
        long interval = TimeSpan.FromSeconds(recordedEvent.SendInterval).Ticks;
        long sinceStart = (nowUtc - recordedEvent.StartTime).Ticks;
        return recordedEvent.StartTime.AddTicks(sinceStart / interval * interval);
    }

    /// <summary>Remembers the recorder's first tick, i.e. when the Api started counting.</summary>
    public void NoteTick(DateTime nowUtc)
    {
        lock (_lock)
        {
            _firstTick ??= nowUtc;
        }
    }

    /// <summary>
    /// True while the live counts cannot be trusted yet: right after the Api started, the monitor
    /// has no positions until every phone has sent again, so the counts would drop towards 0. No
    /// moment is stored for the event until one window (<see cref="LiveEventMonitor.WindowFor"/>)
    /// has passed since the first tick; history then has a gap instead of a false drop.
    /// </summary>
    public bool IsWarmingUp(Event recordedEvent, DateTime nowUtc)
    {
        lock (_lock)
        {
            return _firstTick == null || nowUtc - _firstTick.Value < LiveEventMonitor.WindowFor(recordedEvent);
        }
    }

    /// <summary>
    /// The last moment stored for the event since the Api started, or null if none has been. Then
    /// the moment may already be in main-db from before a restart, so the caller checks that.
    /// </summary>
    public DateTime? LastStored(Guid eventId)
    {
        lock (_lock)
        {
            return _lastStored.TryGetValue(eventId, out DateTime last) ? last : null;
        }
    }

    /// <summary>Remembers that the moment is stored (or was already), so it is not stored again.</summary>
    public void MarkStored(Guid eventId, DateTime slot)
    {
        lock (_lock)
        {
            _lastStored[eventId] = slot;
        }
    }
}
