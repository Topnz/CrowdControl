using System.Globalization;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>A notification that a zone has reached 90 % of its capacity or gone over it (ID-27).</summary>
public sealed record CapacityAlert(Guid ZoneId, string ZoneName, ZoneLevel Level, int Count, int Capacity)
{
    /// <summary>"Hall A has reached 90 % of its capacity (452 / 500)." or "Hall A is over capacity (520 / 500)."</summary>
    public string Text => Level == ZoneLevel.Over
        ? string.Create(CultureInfo.InvariantCulture, $"{ZoneName} is over capacity ({Count:N0} / {Capacity:N0}).")
        : string.Create(CultureInfo.InvariantCulture,
            $"{ZoneName} has reached {(int)(ZoneStatus.WarningShare * 100)} % of its capacity ({Count:N0} / {Capacity:N0}).");
}

/// <summary>
/// Decides when the organizer is notified about a zone's capacity (ID-27): when the zone's level
/// rises to Warning (at least 90 %) or to Over, also on the first snapshot the page gets. A zone
/// that stays at its level is not notified again; one that drops below it and rises again is.
/// Uses the same rule as the zone's colour (<see cref="ZoneStatus.LevelFor"/>).
/// </summary>
public sealed class CapacityAlerts
{
    private readonly Dictionary<Guid, ZoneLevel> _lastLevels = new Dictionary<Guid, ZoneLevel>();

    /// <summary>The alerts for the zones whose level rose since the last call.</summary>
    public IReadOnlyList<CapacityAlert> Update(IEnumerable<ZoneStatus> zones)
    {
        List<CapacityAlert> alerts = new List<CapacityAlert>();
        HashSet<Guid> seen = new HashSet<Guid>();

        foreach (ZoneStatus zone in zones)
        {
            Guid zoneId = zone.Zone.ZoneId;
            seen.Add(zoneId);

            // No count yet: keep what is known, so a snapshot without the zone does not reset it
            if (zone.Count is not int count)
            {
                continue;
            }

            ZoneLevel level = zone.Level;
            ZoneLevel last = _lastLevels.GetValueOrDefault(zoneId, ZoneLevel.None);
            _lastLevels[zoneId] = level;

            if (level is ZoneLevel.Warning or ZoneLevel.Over && level > last && zone.Capacity is int capacity)
            {
                alerts.Add(new CapacityAlert(zoneId, zone.Zone.Name, level, count, capacity));
            }
        }

        // Deleted zones are forgotten
        foreach (Guid zoneId in _lastLevels.Keys.Where(zoneId => !seen.Contains(zoneId)).ToList())
        {
            _lastLevels.Remove(zoneId);
        }

        return alerts;
    }

    /// <summary>Forgets every zone, e.g. when the page shows another event.</summary>
    public void Reset() => _lastLevels.Clear();
}
