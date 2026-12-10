namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>A zone's live count in HeatmapSnapshot v1.</summary>
public class ZoneCountDto
{
    /// <summary>The zone's name; unique within the event.</summary>
    public string Name { get; set; } = "";

    /// <summary>The zone's capacity, or null when it has none (ID-27).</summary>
    public int? Capacity { get; set; }

    /// <summary>The participants in the zone.</summary>
    public int Count { get; set; }
}
