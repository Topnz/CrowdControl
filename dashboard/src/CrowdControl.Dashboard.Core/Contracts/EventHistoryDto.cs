namespace CrowdControl.Dashboard.Core.Contracts;

// Written by hand against contracts/schemas/rest/EventHistory.v1.json (ID-37). History stores
// participant counts, not grid cells (CLAUDE.md §1.4). Zone names and capacities are not in it:
// they are the zone's current ones, from the event (EventDto.Zones).

/// <summary>An event's stored moments in a time range, oldest first. The times are UTC.</summary>
public class EventHistoryDto
{
    public required Guid EventId { get; init; }
    public required List<HistoryEntryDto> Entries { get; init; }
}

/// <summary>The distinct participants in the event, and in each of its zones, at one stored moment.</summary>
public class HistoryEntryDto
{
    public required DateTime Timestamp { get; init; }
    public required int ParticipantCount { get; init; }
    public required List<HistoryZoneCountDto> Zones { get; init; }
}

/// <summary>The distinct participants in one zone at the entry's moment (ZoneCount in the schema).</summary>
public class HistoryZoneCountDto
{
    public required Guid ZoneId { get; init; }
    public required int ParticipantCount { get; init; }
}
