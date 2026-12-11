using CrowdControl.Domain;

namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// The live overview (ID-17, ID-26): keeps each participant's latest position per event and
/// builds one heatmap snapshot per running event from them.
/// <para>
/// A snapshot is built from scratch every time with a new <see cref="GridAggregator"/> for the
/// event, so cell and zone counts are the number of participants there <em>now</em>, not
/// positions that add up. Because the positions are kept, a zone created a moment ago is counted
/// in the next snapshot with the participants already inside it (ID-26).
/// </para>
/// <para>
/// Session IDs and positions only live in memory and are never persisted (CLAUDE.md §1.4).
/// Thread safe: positions arrive on the RabbitMQ client's threads while the broadcaster reads.
/// </para>
/// </summary>
public sealed class LiveEventMonitor : ILiveEventMonitor
{
    /// <summary>
    /// A participant counts while their latest position is at most two send intervals old, so a
    /// phone that is a little late is not dropped between two positions, but never less than
    /// this, so a short interval does not make the counts flicker.
    /// </summary>
    public static readonly TimeSpan MinimumWindow = TimeSpan.FromSeconds(30);

    private readonly object _lock = new object();
    private readonly Dictionary<Guid, Event> _events = new Dictionary<Guid, Event>();
    private readonly Dictionary<Guid, Dictionary<Guid, LatestPosition>> _positions = new Dictionary<Guid, Dictionary<Guid, LatestPosition>>();
    // Events whose positions are dropped: not in main-db (e.g. ingestion's demo event) or ended
    private readonly HashSet<Guid> _ignored = new HashSet<Guid>();

    /// <summary>How long a participant counts after their latest position in this event.</summary>
    public static TimeSpan WindowFor(Event monitoredEvent)
    {
        TimeSpan twoIntervals = TimeSpan.FromSeconds(2 * monitoredEvent.SendInterval);
        return twoIntervals > MinimumWindow ? twoIntervals : MinimumWindow;
    }

    /// <summary>Stores a participant's position, replacing their previous one in the event.</summary>
    public void Add(Guid eventId, Guid sessionId, GeoPoint position, DateTime receivedAtUtc)
    {
        lock (_lock)
        {
            if (_ignored.Contains(eventId))
            {
                return;
            }
            if (!_positions.TryGetValue(eventId, out Dictionary<Guid, LatestPosition>? sessions))
            {
                sessions = new Dictionary<Guid, LatestPosition>();
                _positions[eventId] = sessions;
            }
            sessions[sessionId] = new LatestPosition(position, receivedAtUtc);
        }
    }

    /// <inheritdoc />
    public void EventChanged(Event changedEvent)
    {
        ArgumentNullException.ThrowIfNull(changedEvent);
        lock (_lock)
        {
            _events[changedEvent.Id] = changedEvent;
            _ignored.Remove(changedEvent.Id);
        }
    }

    /// <inheritdoc />
    public void EventDeleted(Guid eventId)
    {
        lock (_lock)
        {
            _events.Remove(eventId);
            _positions.Remove(eventId);
        }
    }

    /// <summary>
    /// Events that have received positions but are not known here yet, e.g. after the Api has
    /// restarted. The caller loads them from main-db and passes each to <see cref="EventChanged"/>,
    /// or to <see cref="Ignore"/> if main-db does not have it.
    /// </summary>
    public IReadOnlyList<Guid> EventIdsWithoutEvent()
    {
        lock (_lock)
        {
            return _positions.Keys.Where(eventId => !_events.ContainsKey(eventId)).ToList();
        }
    }

    /// <summary>Drops the event's positions and ignores new ones until <see cref="EventChanged"/>.</summary>
    public void Ignore(Guid eventId)
    {
        lock (_lock)
        {
            _ignored.Add(eventId);
            _events.Remove(eventId);
            _positions.Remove(eventId);
        }
    }

    /// <summary>
    /// One snapshot per running event, also without participants (counts 0), so a new zone shows
    /// 0 instead of no data. Forgets participants whose latest position is older than the window,
    /// and events that have ended.
    /// </summary>
    public IReadOnlyList<HeatmapSnapshot> TakeSnapshots(DateTime nowUtc)
    {
        List<HeatmapSnapshot> snapshots = new List<HeatmapSnapshot>();
        lock (_lock)
        {
            foreach (Event monitoredEvent in _events.Values.ToList())
            {
                if (monitoredEvent.EndTime <= nowUtc)
                {
                    Ignore(monitoredEvent.Id);
                    continue;
                }
                if (monitoredEvent.StartTime > nowUtc)
                {
                    continue;
                }

                GridAggregator aggregator = new GridAggregator(monitoredEvent);
                if (_positions.TryGetValue(monitoredEvent.Id, out Dictionary<Guid, LatestPosition>? sessions))
                {
                    DateTime oldestCounted = nowUtc - WindowFor(monitoredEvent);
                    foreach (Guid sessionId in sessions.Keys.ToList())
                    {
                        LatestPosition latest = sessions[sessionId];
                        if (latest.ReceivedAtUtc < oldestCounted)
                        {
                            sessions.Remove(sessionId);
                            continue;
                        }
                        aggregator.Add(latest.Position.Latitude, latest.Position.Longitude);
                    }
                }
                snapshots.Add(aggregator.GetSnapshot());
            }
        }
        return snapshots;
    }

    /// <summary>
    /// The live counts of every running event at <paramref name="nowUtc"/>, by zone ID, for
    /// history (ID-37): the same participants as in <see cref="TakeSnapshots"/>, so history shows
    /// what the organizer saw live. A running event without participants gives 0. Changes
    /// nothing: forgetting old participants and ended events is left to <see cref="TakeSnapshots"/>.
    /// </summary>
    public IReadOnlyList<LiveCounts> CountRunningEvents(DateTime nowUtc)
    {
        List<LiveCounts> counts = new List<LiveCounts>();
        lock (_lock)
        {
            foreach (Event monitoredEvent in _events.Values)
            {
                if (monitoredEvent.StartTime > nowUtc || monitoredEvent.EndTime <= nowUtc)
                {
                    continue;
                }

                DateTime oldestCounted = nowUtc - WindowFor(monitoredEvent);
                List<GeoPoint> counted = _positions.TryGetValue(monitoredEvent.Id, out Dictionary<Guid, LatestPosition>? sessions)
                    ? sessions.Values
                        .Where(latest => latest.ReceivedAtUtc >= oldestCounted)
                        .Select(latest => latest.Position)
                        .ToList()
                    : new List<GeoPoint>();

                // The domain's rule, as in GridAggregator: a participant in overlapping zones, or
                // on an edge two zones share, counts in each of them
                List<ZoneLiveCount> zones = monitoredEvent.Zones
                    .Select(zone => new ZoneLiveCount(zone.Id, counted.Count(zone.Boundary.Contains)))
                    .ToList();
                counts.Add(new LiveCounts(monitoredEvent, counted.Count, zones));
            }
        }
        return counts;
    }

    private sealed record LatestPosition(GeoPoint Position, DateTime ReceivedAtUtc);
}

/// <summary>One running event's live counts at a moment (ID-37).</summary>
/// <param name="Event">The event as the monitor knows it, with its current zones and send interval.</param>
/// <param name="ParticipantCount">Distinct participants counted in the event.</param>
/// <param name="Zones">One count per zone of the event, also 0.</param>
public sealed record LiveCounts(Event Event, int ParticipantCount, IReadOnlyList<ZoneLiveCount> Zones);

/// <summary>Distinct participants counted in one zone.</summary>
public sealed record ZoneLiveCount(Guid ZoneId, int ParticipantCount);
