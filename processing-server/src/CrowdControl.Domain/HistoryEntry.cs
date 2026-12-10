namespace CrowdControl.Domain;

/// <summary>
/// The number of distinct participants inside an event at a timestamp (ID-37/38). History stores
/// counts only, never grid cells or session IDs (CLAUDE.md §1.4). Deleted after 24 months (ID-39).
/// </summary>
public class HistoryEntry
{
    /// <summary>The event the count belongs to.</summary>
    public Guid EventId { get; private set; }
    /// <summary>The stored moment (UTC).</summary>
    public DateTime Timestamp { get; private set; }
    /// <summary>The distinct participants in the event area at the moment.</summary>
    public int ParticipantCount { get; private set; }

    /// <summary>Creates an entry; throws for a negative count.</summary>
    public HistoryEntry(Guid eventId, DateTime timestamp, int participantCount)
    {
        if (eventId == Guid.Empty)
        {
            throw new ArgumentException("Event id must not be empty", nameof(eventId));
        }
        if (participantCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(participantCount), participantCount,
                "Participant count must not be negative");
        }
        EventId = eventId;
        Timestamp = timestamp;
        ParticipantCount = participantCount;
    }
}
