namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Counts distinct participants per event and per zone within the current window.
/// A participant is identified by its pseudonymous session ID, so a device that sends several
/// positions in one window is counted once. The session IDs only live in memory and are dropped
/// every time <see cref="TakeCounts"/> is called; they are never persisted (CLAUDE.md §1.4).
/// Thread safe: positions arrive on the RabbitMQ client's threads while the recorder reads.
/// </summary>
public class ParticipantCounter
{
    private readonly object _lock = new object();
    private Dictionary<Guid, EventWindow> _events = new Dictionary<Guid, EventWindow>();

    public void Add(Guid eventId, Guid sessionId, IReadOnlyList<Guid> zoneIds)
    {
        lock (_lock)
        {
            if (!_events.TryGetValue(eventId, out EventWindow? window))
            {
                window = new EventWindow();
                _events[eventId] = window;
            }

            window.Sessions.Add(sessionId);

            foreach (Guid zoneId in zoneIds)
            {
                if (!window.ZoneSessions.TryGetValue(zoneId, out HashSet<Guid>? zoneSessions))
                {
                    zoneSessions = new HashSet<Guid>();
                    window.ZoneSessions[zoneId] = zoneSessions;
                }
                zoneSessions.Add(sessionId);
            }
        }
    }

    /// <summary>
    /// Returns the counts for the window that has just ended and starts a new, empty window.
    /// Only events (and zones) that received at least one position in the window are included.
    /// </summary>
    public IReadOnlyList<EventParticipantCount> TakeCounts()
    {
        Dictionary<Guid, EventWindow> ended;
        lock (_lock)
        {
            ended = _events;
            _events = new Dictionary<Guid, EventWindow>();
        }

        // The ended window is no longer shared, so it can be read without the lock
        List<EventParticipantCount> counts = new List<EventParticipantCount>();
        foreach ((Guid eventId, EventWindow window) in ended)
        {
            List<ZoneParticipantCount> zoneCounts = window.ZoneSessions
                .Select(zone => new ZoneParticipantCount(zone.Key, zone.Value.Count))
                .ToList();
            counts.Add(new EventParticipantCount(eventId, window.Sessions.Count, zoneCounts));
        }
        return counts;
    }

    private sealed class EventWindow
    {
        public HashSet<Guid> Sessions { get; } = new HashSet<Guid>();
        public Dictionary<Guid, HashSet<Guid>> ZoneSessions { get; } = new Dictionary<Guid, HashSet<Guid>>();
    }
}

/// <summary>Distinct participants in one event during a window, with the zones they were in.</summary>
public record EventParticipantCount(Guid EventId, int ParticipantCount, IReadOnlyList<ZoneParticipantCount> Zones);

/// <summary>Distinct participants in one zone during a window.</summary>
public record ZoneParticipantCount(Guid ZoneId, int ParticipantCount);
