namespace CrowdControl.Domain;

/// <summary>
/// The number of distinct participants inside a zone at a timestamp (ID-37/38). Who is inside is
/// decided by the zone's boundary in processing-server (ID-25, decision 9). Deleted after 24 months (ID-39).
/// </summary>
public class ZoneHistoryEntry
{
    /// <summary>The zone the count belongs to.</summary>
    public Guid ZoneId { get; private set; }
    /// <summary>The stored moment (UTC).</summary>
    public DateTime Timestamp { get; private set; }
    /// <summary>The distinct participants in the zone at the moment.</summary>
    public int ParticipantCount { get; private set; }

    /// <summary>Creates an entry; throws for a negative count.</summary>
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
