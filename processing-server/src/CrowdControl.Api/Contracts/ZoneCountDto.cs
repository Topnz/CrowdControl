namespace CrowdControl.Api.Contracts;

/// <summary>A zone's participants in a heatmap snapshot (ZoneCount in HeatmapSnapshot.v1.json).</summary>
public class ZoneCountDto
{
    /// <summary>The zone's name; the dashboard matches zones by it (no zoneId in v1).</summary>
    public string Name { get; set; } = "";

    // Null when the zone has no capacity (sent as JSON null)
    /// <summary>The zone's capacity; null when it has none (ID-27).</summary>
    public int? Capacity { get; set; }

    /// <summary>The number of participants in the zone now.</summary>
    public int Count { get; set; }
}
