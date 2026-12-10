using CrowdControl.Application.ViewHistory;
using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

/// <summary>Maps the history read model (ID-37) to the DTOs the Api returns.</summary>
public static class HistoryMapping
{
    /// <summary>The moments of a range as an EventHistoryDto.</summary>
    public static EventHistoryDto ToDto(this EventHistory history)
    {
        return new EventHistoryDto
        {
            EventId = history.EventId,
            Entries = history.Entries.Select(moment => new HistoryEntryDto
            {
                Timestamp = moment.Timestamp,
                ParticipantCount = moment.ParticipantCount,
                Zones = moment.Zones.Select(zone => new HistoryZoneCountDto
                {
                    ZoneId = zone.ZoneId,
                    ParticipantCount = zone.ParticipantCount
                }).ToList()
            }).ToList()
        };
    }

    /// <summary>The peaks of a range as a HistoryPeaksDto; Event is null when nothing was stored.</summary>
    public static HistoryPeaksDto ToDto(this HistoryPeaks peaks)
    {
        return new HistoryPeaksDto
        {
            EventId = peaks.EventId,
            Event = peaks.Event is HistoryEntry eventPeak
                ? new PeakDto { ParticipantCount = eventPeak.ParticipantCount, Timestamp = eventPeak.Timestamp }
                : null,
            Zones = peaks.Zones.Select(zone => new ZonePeakDto
            {
                ZoneId = zone.ZoneId,
                ParticipantCount = zone.ParticipantCount,
                Timestamp = zone.Timestamp
            }).ToList()
        };
    }
}
