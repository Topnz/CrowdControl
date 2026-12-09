using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// How many of an event's zones are nearly full (amber: 90 % of the capacity up to the capacity)
/// and over capacity (red), by the same rule as the zones' colours (<see cref="ZoneStatus.LevelFor"/>).
/// A zone counts in one of them at most.
/// </summary>
public readonly record struct ZoneWarnings(int NearlyFull, int OverCapacity)
{
    /// <summary>The counts for the zones in one of the event's snapshots.</summary>
    public static ZoneWarnings From(HeatmapSnapshotDto snapshot)
    {
        int nearlyFull = 0;
        int overCapacity = 0;
        foreach (ZoneCountDto zone in snapshot.Zones)
        {
            switch (ZoneStatus.LevelFor(zone.Count, zone.Capacity))
            {
                case ZoneLevel.Warning:
                    nearlyFull++;
                    break;
                case ZoneLevel.Over:
                    overCapacity++;
                    break;
            }
        }

        return new ZoneWarnings(nearlyFull, overCapacity);
    }
}

/// <summary>
/// The sidebar's amber and red circles next to each running event (ID-27): the
/// <see cref="ZoneWarnings"/> from each event's latest snapshot.
/// <para>
/// The Api sends one snapshot per running event to every dashboard (ID-26). HeatmapSnapshot v1
/// only names the event, so events are told apart by name, ignoring case (as
/// <see cref="ZoneStatus.IsFor"/>).
/// </para>
/// </summary>
public sealed class CapacityBadges
{
    private readonly Dictionary<string, ZoneWarnings> _byEventName =
        new Dictionary<string, ZoneWarnings>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Keeps the counts from the snapshot. True when they changed for its event, so the sidebar
    /// only renders again when a circle changes, not on every snapshot.
    /// </summary>
    public bool Update(HeatmapSnapshotDto snapshot)
    {
        ZoneWarnings warnings = ZoneWarnings.From(snapshot);
        if (_byEventName.TryGetValue(snapshot.EventName, out ZoneWarnings shown) && shown == warnings)
        {
            return false;
        }

        _byEventName[snapshot.EventName] = warnings;
        return true;
    }

    /// <summary>The event's counts, or zero for both before its first snapshot.</summary>
    public ZoneWarnings For(EventDto e)
    {
        return _byEventName.TryGetValue(e.Name, out ZoneWarnings warnings) ? warnings : default;
    }

    /// <summary>
    /// Forgets every event's counts, e.g. when the organizer signs out (ID-32), so circles from
    /// the last session are not shown before the next snapshot.
    /// </summary>
    public void Clear()
    {
        _byEventName.Clear();
    }
}
