namespace CrowdControl.Domain;

/// <summary>
/// The number of distinct participants inside an event at a timestamp (ID-37/38). History stores
/// counts only, never grid cells or session IDs (CLAUDE.md §1.4). Deleted after 24 months (ID-39).
/// </summary>
public class HistoryEntry
{
    public Guid EventId { get; private set; }
    public DateTime Timestamp { get; private set; }
    public int ParticipantCount { get; private set; }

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
