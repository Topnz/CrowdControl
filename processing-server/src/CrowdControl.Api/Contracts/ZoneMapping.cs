using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

public static class ZoneMapping
{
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
