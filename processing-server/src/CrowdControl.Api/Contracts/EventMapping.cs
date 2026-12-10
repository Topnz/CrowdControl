using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

/// <summary>Maps the domain's Event to the DTO the Api returns.</summary>
public static class EventMapping
{
    /// <summary>The event with its area and zones as an EventDto.</summary>
    public static EventDto ToDto(this Event source)
    {
        EventDto eventDto = new EventDto
        {
            EventId = source.Id,
            Name = source.Name,
            StartTime = source.StartTime,
            EndTime = source.EndTime,
            SendIntervalSeconds = source.SendInterval,
            Area = source.Perimeter.GeoPoints
                .Select(geoPoint => geoPoint.ToDto())
                .ToList(),
            Zones = source.Zones
                .Select(zone => zone.ToDto())
                .ToList()
        };
        
        return eventDto;
    }
}