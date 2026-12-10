using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

/// <summary>Maps points between the DTO and the domain.</summary>
public static class GeoPointMapping
{
    /// <summary>The domain's point for a point from a request.</summary>
    public static GeoPoint ToDomain(this GeoPointDto geoPointDto)
    {
        GeoPoint geoPoint = new GeoPoint
        {
            Latitude = geoPointDto.Latitude,
            Longitude = geoPointDto.Longitude
        };
        
        return geoPoint;
    }
    
    /// <summary>The DTO for a point of the domain.</summary>
    public static GeoPointDto ToDto(this GeoPoint geoPoint)
    {
        GeoPointDto geoPointDto = new GeoPointDto
        {
            Latitude = geoPoint.Latitude,
            Longitude = geoPoint.Longitude
        };
        
        return geoPointDto;
    }
}