using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>How full a zone is, which decides its colour on the Active Event page.</summary>
public enum ZoneLevel
{
    /// <summary>No count yet, or the zone has no capacity.</summary>
    None,

    /// <summary>Below 90 % of the capacity.</summary>
    Ok,

    /// <summary>At least 90 % of the capacity, up to and including the capacity (amber, ID-27).</summary>
    Warning,

    /// <summary>More participants than the capacity (red, "Over capacity").</summary>
    Over
}

/// <summary>
/// One zone of an event with its latest count from the heatmap snapshot, for the zone list and
/// the labels on the map (Balsamiq "Active Event – Overview").
/// <para>
/// HeatmapSnapshot v1 has no zone IDs, so the count is found by the zone's name, which is unique
/// within an event ignoring case (ID-25, decision 4). The 90 % colours the zone and decides the
/// sidebar's circles (CapacityBadges, ID-27).
/// </para>
/// </summary>
public sealed class ZoneStatus
{
    /// <summary>The share of the capacity from which a zone is shown as nearly full.</summary>
    public const double WarningShare = 0.9;

    private ZoneStatus(ZoneDto zone, int? count, int? capacity)
    {
        Zone = zone;
        Count = count;
        Capacity = capacity;
    }

    /// <summary>The zone.</summary>
    public ZoneDto Zone { get; }

    /// <summary>The latest count, or null when the snapshot has no count for the zone.</summary>
    public int? Count { get; }

    /// <summary>The zone's capacity from the snapshot, else from the event (ID-27), or null when it has none.</summary>
    public int? Capacity { get; }

    /// <summary>The count as a whole percentage of the capacity, or null without both.</summary>
    public int? Percent => Count is int count && Capacity is int capacity && capacity > 0
        ? (int)Math.Round(100.0 * count / capacity, MidpointRounding.AwayFromZero)
        : null;

    /// <summary>The zone's level: none, ok, warning (90 % or more) or over capacity (ID-27).</summary>
    public ZoneLevel Level => LevelFor(Count, Capacity);

    /// <summary>How full a zone with this count and capacity is; also used for history (ID-38).</summary>
    public static ZoneLevel LevelFor(int? count, int? capacity)
    {
        if (count is not int participants || capacity is not int limit || limit <= 0)
        {
            return ZoneLevel.None;
        }

        if (participants > limit)
        {
            return ZoneLevel.Over;
        }

        return participants >= WarningShare * limit ? ZoneLevel.Warning : ZoneLevel.Ok;
    }

    /// <summary>
    /// The smallest count at which a zone with this capacity is nearly full (Warning), e.g. 450
    /// for 500: "Notify at 90 %" in the event form. The same comparison as <see cref="LevelFor"/>.
    /// </summary>
    public static int NotifyAt(int capacity)
    {
        int count = (int)Math.Floor(WarningShare * capacity);
        return count >= WarningShare * capacity ? count : count + 1;
    }

    /// <summary>
    /// Each of the event's zones, in the event's order, with its count from
    /// <paramref name="snapshot"/> (null when there is no snapshot yet). The capacity is the
    /// snapshot's, or the zone's own before the first snapshot.
    /// </summary>
    public static IReadOnlyList<ZoneStatus> For(EventDto e, HeatmapSnapshotDto? snapshot)
    {
        return e.Zones.Select(zone =>
        {
            ZoneCountDto? count = snapshot?.Zones.FirstOrDefault(
                candidate => string.Equals(candidate.Name, zone.Name, StringComparison.OrdinalIgnoreCase));
            return new ZoneStatus(zone, count?.Count, count is null ? zone.Capacity : count.Capacity);
        }).ToList();
    }

    /// <summary>
    /// Whether <paramref name="snapshot"/> belongs to the event. The Api sends one snapshot per
    /// running event to every dashboard (ID-26), and v1 only names the event, ignoring case.
    /// </summary>
    public static bool IsFor(EventDto e, HeatmapSnapshotDto snapshot)
    {
        return string.Equals(snapshot.EventName, e.Name, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether the snapshot has other zones than the event: a zone was created or deleted
    /// elsewhere, e.g. in another tab, so the page should fetch the event again (ID-26).
    /// </summary>
    public static bool ZonesDiffer(EventDto e, HeatmapSnapshotDto snapshot)
    {
        HashSet<string> eventZones = new HashSet<string>(
            e.Zones.Select(zone => zone.Name), StringComparer.OrdinalIgnoreCase);
        return !eventZones.SetEquals(snapshot.Zones.Select(zone => zone.Name));
    }

    /// <summary>
    /// The snapshot's zone names in one string, the same whatever the order and case, so a page
    /// can remember which set of zones it has already fetched the event for.
    /// </summary>
    public static string ZoneNamesKey(HeatmapSnapshotDto snapshot)
    {
        return string.Join('\n', snapshot.Zones
            .Select(zone => zone.Name.ToUpperInvariant())
            .Order(StringComparer.Ordinal));
    }
}
