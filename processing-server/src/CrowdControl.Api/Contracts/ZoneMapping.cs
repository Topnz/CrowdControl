using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

public static class ZoneMapping
{
    // Capacity is not sent: Zone in common.v1.json has no capacity, since it is only used in
    // processing-server (ID-27)
    public static ZoneDto ToDto(this Zone zone)
    {
        return new ZoneDto
        {
            ZoneId = zone.Id,
            Name = zone.Name,
            Area = zone.Boundary.GeoPoints
                .Select(geoPoint => geoPoint.ToDto())
                .ToList()
        };
    }
}
