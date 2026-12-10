namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// The participants counted inside one zone.
/// </summary>
public class ZoneCount
{
    /// <summary>The zone's name.</summary>
    public string Name { get; set; } = "";

    // Null when the zone has no capacity
    /// <summary>The zone's capacity; null when it has none (ID-27).</summary>
    public int? Capacity { get; set; }

    /// <summary>The number of participants in the zone.</summary>
    public int Count { get; set; }
}
