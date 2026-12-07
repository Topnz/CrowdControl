namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// A zone's label on the map: the name on the first line, the count (e.g. "452/500") on the second,
/// or null for no count yet, and "none", "ok", "warning" or "over" for the colour. Sent to
/// updateZoneLabels in map.js through MapService (ID-20).
/// </summary>
public sealed record ZoneLabel(Guid ZoneId, string Name, string? Count, string Level)
{
    /// <summary>The label for a zone's count, with "/capacity" when the zone has a capacity.</summary>
    public static ZoneLabel For(Guid zoneId, string name, int? count, int? capacity, ZoneLevel level) =>
        new(zoneId,
            name,
            count is int shown ? $"{shown}{(capacity is int max ? $"/{max}" : "")}" : null,
            level.ToString().ToLowerInvariant());
}
