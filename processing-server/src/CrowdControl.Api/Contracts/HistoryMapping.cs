using CrowdControl.Application.ViewHistory;
using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

public static class HistoryMapping
{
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
