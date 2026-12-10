namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/HistoryPeaks.v1.json (ID-37). The times are UTC.</summary>
public class HistoryPeaksDto
{
    public required Guid EventId { get; set; }

    // Null when nothing was stored in the range (sent as JSON null, not left out)
    public required PeakDto? Event { get; set; }

    public required List<ZonePeakDto> Zones { get; set; }
}

/// <summary>The highest count and the first moment it was reached (Peak in HistoryPeaks.v1.json).</summary>
public class PeakDto
{
    public required int ParticipantCount { get; set; }
    public required DateTime Timestamp { get; set; }
}

/// <summary>A zone's peak (ZonePeak in HistoryPeaks.v1.json).</summary>
public class ZonePeakDto
{
    public required Guid ZoneId { get; set; }
    public required int ParticipantCount { get; set; }
    public required DateTime Timestamp { get; set; }
}
