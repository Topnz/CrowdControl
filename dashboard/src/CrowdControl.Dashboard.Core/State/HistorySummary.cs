using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>One row of the History page's table: a zone, or the whole event.</summary>
/// <param name="Name">The zone's name, or "Whole event".</param>
/// <param name="ZoneId">The zone's ID, or null for the whole event.</param>
/// <param name="Capacity">The zone's capacity at the shown moment, or null.</param>
/// <param name="Now">The count at the shown moment, or null when that entry has no count for it.</param>
/// <param name="Peak">The highest count in the loaded range (0 without entries).</param>
/// <param name="PeakAt">When the peak was first reached, or null without entries.</param>
/// <param name="WentOverCapacity">True when the zone was over its capacity at some point in the range.</param>
public sealed record HistoryRow(string Name, Guid? ZoneId, int? Capacity, int? Now, int Peak, DateTime? PeakAt, bool WentOverCapacity)
{
    /// <summary>How full the zone was at the shown moment, for its colour on the map.</summary>
    public ZoneLevel Level => ZoneStatus.LevelFor(Now, Capacity);
}

/// <summary>
/// The History page's numbers (Balsamiq "History", ID-38) for one moment in a loaded range:
/// per zone and for the whole event, the count then ("Now"), and the highest count in the range
/// ("Peak", "Peak at"). Zones are matched by ID, and listed in the event's order.
/// </summary>
public sealed class HistorySummary
{
    private HistorySummary(HistoryEntryDto? shown, IReadOnlyList<HistoryRow> zones, HistoryRow wholeEvent)
    {
        Shown = shown;
        Zones = zones;
        WholeEvent = wholeEvent;
    }

    /// <summary>The entry shown: the last one at or before the chosen moment, or null without entries.</summary>
    public HistoryEntryDto? Shown { get; }

    public IReadOnlyList<HistoryRow> Zones { get; }

    public HistoryRow WholeEvent { get; }

    /// <param name="e">The event, for its zones and their order.</param>
    /// <param name="entries">The loaded entries, oldest first.</param>
    /// <param name="moment">The chosen moment (UTC).</param>
    public static HistorySummary For(EventDto e, IReadOnlyList<HistoryEntryDto> entries, DateTime moment)
    {
        HistoryEntryDto? shown = entries.LastOrDefault(entry => entry.Timestamp <= moment) ?? entries.FirstOrDefault();

        List<HistoryRow> zones = e.Zones.Select(zone =>
        {
            List<(DateTime Timestamp, ZoneHistoryEntryDto Count)> counts = entries
                .SelectMany(entry => entry.Zones
                    .Where(count => count.ZoneId == zone.ZoneId)
                    .Select(count => (entry.Timestamp, count)))
                .ToList();
            ZoneHistoryEntryDto? now = shown?.Zones.FirstOrDefault(count => count.ZoneId == zone.ZoneId);
            // The first entry with the highest count, so "Peak at" is when the peak was first reached
            (DateTime Timestamp, ZoneHistoryEntryDto Count)? peak = null;
            foreach ((DateTime Timestamp, ZoneHistoryEntryDto Count) candidate in counts)
            {
                if (peak is null || candidate.Count.ParticipantCount > peak.Value.Count.ParticipantCount)
                {
                    peak = candidate;
                }
            }

            return new HistoryRow(
                zone.Name,
                zone.ZoneId,
                now?.Capacity,
                now?.ParticipantCount,
                peak?.Count.ParticipantCount ?? 0,
                peak?.Timestamp,
                counts.Any(c => c.Count.Capacity is int capacity && c.Count.ParticipantCount > capacity));
        }).ToList();

        HistoryEntryDto? eventPeak = null;
        foreach (HistoryEntryDto entry in entries)
        {
            if (eventPeak is null || entry.ParticipantCount > eventPeak.ParticipantCount)
            {
                eventPeak = entry;
            }
        }
        HistoryRow wholeEvent = new HistoryRow(
            "Whole event",
            null,
            null,
            shown?.ParticipantCount,
            eventPeak?.ParticipantCount ?? 0,
            eventPeak?.Timestamp,
            false);

        return new HistorySummary(shown, zones, wholeEvent);
    }
}
