using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

/// <summary>Maps the domain's Zone to the DTO the Api returns.</summary>
public static class ZoneMapping
{
    /// <summary>The zone with its area and capacity as a ZoneDto.</summary>
    public static ZoneDto ToDto(this Zone zone)
    {
        return new ZoneDto
        {
            ZoneId = zone.Id,
            Name = zone.Name,
            Area = zone.Boundary.GeoPoints
                .Select(geoPoint => geoPoint.ToDto())
                .ToList(),
            Capacity = zone.Capacity
        };
    }
}
