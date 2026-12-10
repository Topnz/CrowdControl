using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>One row of the History page's table: a zone, or the whole event.</summary>
/// <param name="Name">The zone's name, or "Whole event".</param>
/// <param name="ZoneId">The zone's ID, or null for the whole event.</param>
/// <param name="Capacity">The zone's capacity (its current one; history does not store it), or null.</param>
/// <param name="Now">The count at the chosen moment, or null when no moment is chosen or it has no count for the zone.</param>
/// <param name="Peak">The highest count on the chosen day, or null when nothing was stored that day.</param>
/// <param name="PeakAt">When the peak was first reached that day, or null.</param>
/// <param name="WentOverCapacity">True when the day's peak was over the zone's capacity.</param>
public sealed record HistoryRow(string Name, Guid? ZoneId, int? Capacity, int? Now, int? Peak, DateTime? PeakAt, bool WentOverCapacity)
{
    /// <summary>How full the zone was at the chosen moment, for its colour on the map.</summary>
    public ZoneLevel Level => ZoneStatus.LevelFor(Now, Capacity);

    /// <summary>
    /// How full the zone was at the day's peak, for the colour of the Peak number: amber from 90 %
    /// of the capacity, red over it, like the live overview (ID-27).
    /// </summary>
    public ZoneLevel PeakLevel => ZoneStatus.LevelFor(Peak, Capacity);
}

/// <summary>
/// The History page's numbers (ID-37) for the chosen moment and day: per zone and for the whole
/// event, the count at the moment ("Now") and the day's highest count ("Peak", "Peak at"). Zones
/// are matched by ID and listed in the event's order.
/// </summary>
public sealed class HistorySummary
{
    public const string WholeEventName = "Whole event";

    private HistorySummary(HistoryEntryDto? shown, IReadOnlyList<HistoryRow> zones, HistoryRow wholeEvent)
    {
        Shown = shown;
        Zones = zones;
        WholeEvent = wholeEvent;
    }

    /// <summary>The moment shown, or null when none is chosen.</summary>
    public HistoryEntryDto? Shown { get; }

    /// <summary>One row per zone, in the event's order.</summary>
    public IReadOnlyList<HistoryRow> Zones { get; }

    /// <summary>The row for the whole event area.</summary>
    public HistoryRow WholeEvent { get; }

    /// <summary>The rows for the chosen moment and the day's peaks.</summary>
    /// <param name="e">The event, for its zones, their order, names and capacities.</param>
    /// <param name="shown">The chosen moment, or null.</param>
    /// <param name="peaks">The chosen day's peaks, or null before they are loaded.</param>
    public static HistorySummary For(EventDto e, HistoryEntryDto? shown, HistoryPeaksDto? peaks)
    {
        List<HistoryRow> zones = e.Zones.Select(zone =>
        {
            HistoryZoneCountDto? now = shown?.Zones.FirstOrDefault(count => count.ZoneId == zone.ZoneId);
            ZonePeakDto? peak = peaks?.Zones.FirstOrDefault(candidate => candidate.ZoneId == zone.ZoneId);
            return new HistoryRow(
                zone.Name,
                zone.ZoneId,
                zone.Capacity,
                now?.ParticipantCount,
                peak?.ParticipantCount,
                peak?.Timestamp,
                zone.Capacity is int capacity && peak is not null && peak.ParticipantCount > capacity);
        }).ToList();

        HistoryRow wholeEvent = new HistoryRow(
            WholeEventName,
            null,
            null,
            shown?.ParticipantCount,
            peaks?.Event?.ParticipantCount,
            peaks?.Event?.Timestamp,
            false);

        return new HistorySummary(shown, zones, wholeEvent);
    }
}
