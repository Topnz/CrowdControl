using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Collects the positions of the current window per event and participant, so history counts
/// distinct participants and not positions. A participant is identified by its pseudonymous
/// session ID. The session IDs and positions only live in memory and are dropped every time
/// <see cref="TakeWindow"/> is called; they are never persisted (CLAUDE.md §1.4).
/// Which zones a participant was in is decided later by <see cref="EventWindow.CountInside"/>
/// with the zones' own boundaries, not by the zoneIds from ingestion-server (ID-25, decision 9).
/// Thread safe: positions arrive on the RabbitMQ client's threads while the recorder reads.
/// </summary>
public class ParticipantCounter
{
    private readonly object _lock = new object();
    private Dictionary<Guid, Dictionary<Guid, List<GeoPoint>>> _events = new();

    public void Add(Guid eventId, Guid sessionId, GeoPoint position)
    {
        lock (_lock)
        {
            if (!_events.TryGetValue(eventId, out Dictionary<Guid, List<GeoPoint>>? sessions))
            {
                sessions = new Dictionary<Guid, List<GeoPoint>>();
                _events[eventId] = sessions;
            }
            if (!sessions.TryGetValue(sessionId, out List<GeoPoint>? positions))
            {
                positions = new List<GeoPoint>();
                sessions[sessionId] = positions;
            }
            positions.Add(position);
        }
    }

    /// <summary>
    /// Returns the window that has just ended and starts a new, empty window.
    /// Only events that received at least one position in the window are included.
    /// </summary>
    public IReadOnlyList<EventWindow> TakeWindow()
    {
        Dictionary<Guid, Dictionary<Guid, List<GeoPoint>>> ended;
        lock (_lock)
        {
            ended = _events;
            _events = new Dictionary<Guid, Dictionary<Guid, List<GeoPoint>>>();
        }

        // The ended window is no longer shared, so it can be read without the lock
        return ended
            .Select(entry => new EventWindow(entry.Key, entry.Value))
            .ToList();
    }
}

/// <summary>The positions one event received during a window, grouped by participant.</summary>
public sealed class EventWindow
{
    private readonly IReadOnlyDictionary<Guid, List<GeoPoint>> _positionsBySession;

    internal EventWindow(Guid eventId, IReadOnlyDictionary<Guid, List<GeoPoint>> positionsBySession)
    {
        EventId = eventId;
        _positionsBySession = positionsBySession;
    }

    public Guid EventId { get; }

    /// <summary>Distinct participants in the event during the window.</summary>
    public int ParticipantCount => _positionsBySession.Count;

    /// <summary>
    /// Distinct participants with at least one position inside the area during the window.
    /// A participant who moves between zones counts once in each of them, and one in
    /// overlapping zones counts in both. On the edge counts as inside (Boundary.Contains).
    /// </summary>
    public int CountInside(Boundary area)
    {
        return _positionsBySession.Values.Count(positions => positions.Any(area.Contains));
    }
}
