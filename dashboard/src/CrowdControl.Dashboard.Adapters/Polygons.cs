using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Point-in-polygon for the dashboard's made-up data only. The real rule is Boundary.Contains in
/// processing-server, which the dashboard never decides by.
/// </summary>
internal static class Polygons
{
    // Ray casting
    /// <summary>True if the point lies inside the polygon (ray casting).</summary>
    public static bool Contains(List<GeoPointDto> area, double latitude, double longitude)
    {
        bool inside = false;
        for (int i = 0, j = area.Count - 1; i < area.Count; j = i++)
        {
            GeoPointDto a = area[i];
            GeoPointDto b = area[j];
            if ((a.Latitude > latitude) != (b.Latitude > latitude) &&
                longitude < (b.Longitude - a.Longitude) * (latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
