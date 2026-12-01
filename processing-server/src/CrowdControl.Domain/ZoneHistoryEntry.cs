namespace CrowdControl.Domain;

/// <summary>
/// The number of distinct participants inside a zone at a timestamp (ID-37/38). The zone ID is the
/// one ingestion-server sends in <c>zoneIds</c>. Deleted after 24 months (ID-39).
/// </summary>
public class ZoneHistoryEntry
{
    public Guid ZoneId { get; private set; }
    public DateTime Timestamp { get; private set; }
    public int ParticipantCount { get; private set; }

    public ZoneHistoryEntry(Guid zoneId, DateTime timestamp, int participantCount)
    {
        if (zoneId == Guid.Empty)
        {
            throw new ArgumentException("Zone id must not be empty", nameof(zoneId));
        }
        if (participantCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(participantCount), participantCount,
                "Participant count must not be negative");
        }
        ZoneId = zoneId;
        Timestamp = timestamp;
        ParticipantCount = participantCount;
    }
}
