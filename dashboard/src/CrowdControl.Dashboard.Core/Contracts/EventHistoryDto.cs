namespace CrowdControl.Dashboard.Core.Contracts;

// Written by hand against contracts/schemas/rest/EventHistory.v1.json (ID-37). History stores
// participant counts, not grid cells (CLAUDE.md §1.4). Zone names and capacities are not in it:
// they are the zone's current ones, from the event (EventDto.Zones).

/// <summary>An event's stored moments in a time range, oldest first. The times are UTC.</summary>
public class EventHistoryDto
{
    /// <summary>The event's ID.</summary>
    public required Guid EventId { get; init; }
    /// <summary>The stored moments in the range, oldest first.</summary>
    public required List<HistoryEntryDto> Entries { get; init; }
}

/// <summary>The distinct participants in the event, and in each of its zones, at one stored moment.</summary>
public class HistoryEntryDto
{
    /// <summary>The stored moment (UTC).</summary>
    public required DateTime Timestamp { get; init; }
    /// <summary>The participants in the event area at the moment.</summary>
    public required int ParticipantCount { get; init; }
    /// <summary>The participants in each zone at the moment.</summary>
    public required List<HistoryZoneCountDto> Zones { get; init; }
}

/// <summary>The distinct participants in one zone at the entry's moment (ZoneCount in the schema).</summary>
public class HistoryZoneCountDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; init; }
    /// <summary>The participants in the zone at the moment.</summary>
    public required int ParticipantCount { get; init; }
}
