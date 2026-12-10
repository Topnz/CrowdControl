namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/EventHistory.v1.json (ID-37). The times are UTC.</summary>
public class EventHistoryDto
{
    public required Guid EventId { get; set; }
    public required List<HistoryEntryDto> Entries { get; set; }
}

/// <summary>The counts at one stored moment (HistoryEntry in EventHistory.v1.json).</summary>
public class HistoryEntryDto
{
    public required DateTime Timestamp { get; set; }
    public required int ParticipantCount { get; set; }
    public required List<HistoryZoneCountDto> Zones { get; set; }
}

/// <summary>One zone's count at the moment (ZoneCount in EventHistory.v1.json).</summary>
public class HistoryZoneCountDto
{
    public required Guid ZoneId { get; set; }
    public required int ParticipantCount { get; set; }
}
