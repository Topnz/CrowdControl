namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/HistoryPeaks.v1.json (ID-37). The times are UTC.</summary>
public class HistoryPeaksDto
{
    /// <summary>The event the peaks belong to.</summary>
    public required Guid EventId { get; set; }

    // Null when nothing was stored in the range (sent as JSON null, not left out)
    /// <summary>
    /// The whole event's peak; null when nothing was stored in the range (sent as JSON null).
    /// </summary>
    public required PeakDto? Event { get; set; }

    /// <summary>Each zone's peak.</summary>
    public required List<ZonePeakDto> Zones { get; set; }
}

/// <summary>The highest count and the first moment it was reached (Peak in HistoryPeaks.v1.json).</summary>
public class PeakDto
{
    /// <summary>The highest number of participants.</summary>
    public required int ParticipantCount { get; set; }
    /// <summary>The first moment the count was reached.</summary>
    public required DateTime Timestamp { get; set; }
}

/// <summary>A zone's peak (ZonePeak in HistoryPeaks.v1.json).</summary>
public class ZonePeakDto
{
    /// <summary>The zone's ID.</summary>
    public required Guid ZoneId { get; set; }
    /// <summary>The highest number of participants in the zone.</summary>
    public required int ParticipantCount { get; set; }
    /// <summary>The first moment the count was reached.</summary>
    public required DateTime Timestamp { get; set; }
}
