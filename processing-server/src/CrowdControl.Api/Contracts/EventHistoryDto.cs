namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/EventHistory.v1.json (ID-37). The times are UTC.</summary>
public class EventHistoryDto
{
    /// <summary>The event the history belongs to.</summary>
    public required Guid EventId { get; set; }
    /// <summary>The stored moments in the asked range, oldest first.</summary>
    public required List<HistoryEntryDto> Entries { get; set; }
}

/// <summary>The counts at one stored moment (HistoryEntry in EventHistory.v1.json).</summary>
public class HistoryEntryDto
{
    /// <summary>The stored moment.</summary>
    public required DateTime Timestamp { get; set; }
    /// <summary>The participants in the whole event area at the moment.</summary>
    public required int ParticipantCount { get; set; }
    /// <summary>The count of each zone at the moment, in the event's order.</summary>
    public required List<HistoryZoneCountDto> Zones { get; set; }
}

/// <summary>One zone's count at the moment (ZoneCount in EventHistory.v1.json).</summary>
public class HistoryZoneCountDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; set; }
    /// <summary>The participants in the zone at the moment.</summary>
    public required int ParticipantCount { get; set; }
}
