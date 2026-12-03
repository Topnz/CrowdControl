using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// The little geometry the simulator needs to place and move participants. It is not the
/// system's rule for "inside" (that is Boundary.Contains in processing-server's domain); it only
/// keeps simulated positions where they are meant to be.
/// </summary>
public static class Geo
{
    // Metres per degree of latitude, and of longitude at the equator
    private const double MetresPerDegree = 111_320;

    /// <summary>Ray casting: true if the point lies inside the polygon.</summary>
    public static bool Contains(IReadOnlyList<GeoPointDto> polygon, double latitude, double longitude)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            GeoPointDto a = polygon[i];
            GeoPointDto b = polygon[j];
            if ((a.Latitude > latitude) != (b.Latitude > latitude)
                && longitude < (b.Longitude - a.Longitude) * (latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    /// <summary>A random point inside the polygon, drawn from its bounding box until one is inside.</summary>
    public static GeoPointDto RandomPointInside(IReadOnlyList<GeoPointDto> polygon, Random random)
    {
        double south = polygon.Min(point => point.Latitude);
        double north = polygon.Max(point => point.Latitude);
        double west = polygon.Min(point => point.Longitude);
        double east = polygon.Max(point => point.Longitude);
        for (int attempt = 0; attempt < 10_000; attempt++)
        {
            double latitude = south + random.NextDouble() * (north - south);
            double longitude = west + random.NextDouble() * (east - west);
            if (Contains(polygon, latitude, longitude))
            {
                return new GeoPointDto(latitude, longitude);
            }
        }
        throw new InvalidOperationException("Found no point inside the polygon; is it degenerate?");
    }

    /// <summary>The distance in metres between two nearby points (flat approximation).</summary>
    public static double DistanceMetres(GeoPointDto from, GeoPointDto to)
    {
        (double north, double east) = OffsetMetres(from, to);
        return Math.Sqrt(north * north + east * east);
    }

    /// <summary>The point <paramref name="northMetres"/> north and <paramref name="eastMetres"/> east of a point.</summary>
    public static GeoPointDto Move(GeoPointDto from, double northMetres, double eastMetres)
    {
        double latitude = from.Latitude + northMetres / MetresPerDegree;
        double longitude = from.Longitude + eastMetres / (MetresPerDegree * Math.Cos(from.Latitude * Math.PI / 180));
        return new GeoPointDto(latitude, longitude);
    }

    private static (double North, double East) OffsetMetres(GeoPointDto from, GeoPointDto to)
    {
        double north = (to.Latitude - from.Latitude) * MetresPerDegree;
        double east = (to.Longitude - from.Longitude) * MetresPerDegree * Math.Cos(from.Latitude * Math.PI / 180);
        return (north, east);
    }

    /// <summary>The step of at most <paramref name="metres"/> from one point towards another.</summary>
    public static GeoPointDto StepTowards(GeoPointDto from, GeoPointDto to, double metres)
    {
        (double north, double east) = OffsetMetres(from, to);
        double distance = Math.Sqrt(north * north + east * east);
        if (distance <= metres || distance == 0)
        {
            return to;
        }
        return Move(from, north / distance * metres, east / distance * metres);
    }
}
