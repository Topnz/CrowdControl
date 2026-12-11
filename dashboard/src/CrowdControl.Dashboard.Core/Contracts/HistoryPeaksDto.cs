namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The highest counts in a time range (the chosen day on the History page, ID-37), each with the
/// first moment it was reached. Written by hand against contracts/schemas/rest/HistoryPeaks.v1.json.
/// </summary>
public class HistoryPeaksDto
{
    /// <summary>The event's ID.</summary>
    public required Guid EventId { get; init; }

    /// <summary>The event area's peak, or null when nothing was stored in the range.</summary>
    public required PeakDto? Event { get; init; }

    /// <summary>One peak per zone with stored counts in the range.</summary>
    public required List<ZonePeakDto> Zones { get; init; }
}

/// <summary>The highest count and the first moment (UTC) it was reached.</summary>
public class PeakDto
{
    /// <summary>The highest number of participants.</summary>
    public required int ParticipantCount { get; init; }
    /// <summary>The first moment it was reached (UTC).</summary>
    public required DateTime Timestamp { get; init; }
}

/// <summary>A zone's highest count and the first moment (UTC) it was reached.</summary>
public class ZonePeakDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; init; }
    /// <summary>The zone's highest number of participants.</summary>
    public required int ParticipantCount { get; init; }
    /// <summary>The first moment it was reached (UTC).</summary>
    public required DateTime Timestamp { get; init; }
}
