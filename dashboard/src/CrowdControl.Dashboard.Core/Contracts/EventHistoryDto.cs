namespace CrowdControl.Dashboard.Core.Contracts;

// PROVISIONAL: HeatmapHistory in contracts/openapi/processing-api.yaml is still "TODO", so these
// DTOs are the dashboard's proposal, only used by FakeHistoryApi. They follow the stored model
// (CLAUDE.md §1.4): participant counts per event and per zone at a timestamp, no grid cells.
// Agree on the contract (ID-37/38) and start there before the Api implements it.

/// <summary>An event's history in a time range: one entry per timestamp, oldest first. The times are UTC.</summary>
public class EventHistoryDto
{
    public required Guid EventId { get; init; }
    public required List<HistoryEntryDto> Entries { get; init; }
}

/// <summary>The distinct participants in the event, and in each of its zones, at one timestamp.</summary>
public class HistoryEntryDto
{
    public required DateTime Timestamp { get; init; }
    public required int ParticipantCount { get; init; }
    public required List<ZoneHistoryEntryDto> Zones { get; init; }
}

/// <summary>
/// The distinct participants in one zone at the entry's timestamp. Capacity is the zone's capacity
/// then (ID-27), or null without one, so a zone that went over it can be marked.
/// </summary>
public class ZoneHistoryEntryDto
{
    public required Guid ZoneId { get; init; }
    public required string Name { get; init; }
    public int? Capacity { get; init; }
    public required int ParticipantCount { get; init; }
}
