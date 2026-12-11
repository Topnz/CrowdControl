namespace CrowdControl.Domain;

/// <summary>
/// An area drawn as a polygon on the map. Always has at least 3 corners, and its edges do not
/// cross each other; the first corner is not repeated at the end.
/// </summary>
public class Boundary
{
    private List<GeoPoint> _geoPoints = [];

    /// <summary>The corners in drawing order.</summary>
    public IReadOnlyList<GeoPoint> GeoPoints => _geoPoints.AsReadOnly();

    /// <summary>
    /// Creates the area; throws ArgumentException (ParamName area) for fewer than 3 corners or crossing
    /// edges.
    /// </summary>
    public Boundary(IEnumerable<GeoPoint> points)
    {
        AddGeoPoints(points);
    }

    private void AddGeoPoints(IEnumerable<GeoPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        List<GeoPoint> newPoints = points.ToList();

        ValidateGeoPoints(newPoints);

        _geoPoints = newPoints;
    }

    private static void ValidateGeoPoints(List<GeoPoint> points)
    {
        if (points.Count < 3)
        {
            throw new ArgumentException("GeoPoints must contain at least 3 points.", nameof(points));
        }

        if (points.Any(p => p == null))
        {
            throw new ArgumentException("GeoPoints cannot contain null points.", nameof(points));
        }

        // ParamName "area" like the field in the contract, so the 400 names the field for both an
        // event's area and a zone's area
        if (HasCrossingEdges(points))
        {
            throw new ArgumentException("The area's edges must not cross each other", "area");
        }
    }

    /// <summary>
    /// Whether two edges of the polygon cross each other, as in a bow tie. Then "inside" has no
    /// clear meaning, so neither an event's area nor a zone may look like that. Neighbouring edges
    /// share a corner and are not compared. Like <see cref="Contains(Boundary)"/>, only a proper
    /// crossing counts: edges that only touch, e.g. a figure eight meeting in a corner, are not caught.
    /// </summary>
    private static bool HasCrossingEdges(List<GeoPoint> points)
    {
        int count = points.Count;

        for (int first = 0; first < count; first++)
        {
            // first + 1 is the neighbour; for edge 0 the last edge is a neighbour too
            for (int second = first + 2; second < count; second++)
            {
                if (first == 0 && second == count - 1)
                {
                    continue;
                }

                if (SegmentsCross(points[first], points[(first + 1) % count], points[second], points[(second + 1) % count]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The geometry below treats longitude as x and latitude as y on a flat plane. That is precise
    // enough for an event area of a few kilometres; nothing here measures distances.

    // Cross products closer to zero than this count as zero (the three points lie on one line).
    // With coordinates in degrees, 1e-12 corresponds to about 0.01 mm off a 1 km edge, so it only
    // absorbs rounding errors, e.g. when a zone corner is placed exactly on the event's edge.
    private const double Tolerance = 1e-12;

    /// <summary>
    /// Whether the point lies inside the polygon. A point on an edge or on a corner counts as
    /// inside (decision 2 in ID-25). This is the one rule for "the position lies in the zone":
    /// zones are only handled in processing-server.
    /// </summary>
    public bool Contains(GeoPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);

        int previous = _geoPoints.Count - 1;
        for (int i = 0; i < _geoPoints.Count; i++)
        {
            if (IsOnSegment(_geoPoints[previous], _geoPoints[i], point))
            {
                return true;
            }
            previous = i;
        }

        return IsInsideByRayCasting(point);
    }

    /// <summary>
    /// Whether the other polygon lies inside this one (ID-25: a zone inside the event's area).
    /// True when every corner of the other polygon lies inside this one and no edge of the other
    /// polygon crosses an edge of this one. Touching counts as inside: a corner on this polygon's
    /// edge, or an edge running along it, is accepted, so a polygon contains an exact copy of itself.
    /// </summary>
    /// <remarks>
    /// Checking only the corners is not enough: in an L-shaped area, a zone can have all four
    /// corners inside while one of its edges cuts across the missing corner of the L.
    /// One degenerate case is not caught: an edge that leaves and re-enters this polygon exactly
    /// through two of its corners, without crossing any edge. It needs points placed exactly on a
    /// line through two corners, which does not happen with points clicked on a map.
    /// </remarks>
    public bool Contains(Boundary other)
    {
        ArgumentNullException.ThrowIfNull(other);

        foreach (GeoPoint corner in other.GeoPoints)
        {
            if (!Contains(corner))
            {
                return false;
            }
        }

        int previousOther = other.GeoPoints.Count - 1;
        for (int i = 0; i < other.GeoPoints.Count; i++)
        {
            int previousThis = _geoPoints.Count - 1;
            for (int j = 0; j < _geoPoints.Count; j++)
            {
                if (SegmentsCross(other.GeoPoints[previousOther], other.GeoPoints[i], _geoPoints[previousThis], _geoPoints[j]))
                {
                    return false;
                }
                previousThis = j;
            }
            previousOther = i;
        }

        return true;
    }

    // Ray casting: send a ray from the point towards the east and count how many edges it
    // crosses. An odd number means the point is inside. Moved here from PolygonHelper in the
    // Application project (ID-25), so the domain can use it.
    private bool IsInsideByRayCasting(GeoPoint point)
    {
        bool inside = false;
        int previous = _geoPoints.Count - 1;

        for (int i = 0; i < _geoPoints.Count; i++)
        {
            GeoPoint a = _geoPoints[i];
            GeoPoint b = _geoPoints[previous];

            bool edgeCrossesPointLatitude = (a.Latitude > point.Latitude) != (b.Latitude > point.Latitude);
            if (edgeCrossesPointLatitude)
            {
                double crossingLongitude = a.Longitude
                    + (point.Latitude - a.Latitude) * (b.Longitude - a.Longitude) / (b.Latitude - a.Latitude);

                if (point.Longitude < crossingLongitude)
                {
                    inside = !inside;
                }
            }

            previous = i;
        }

        return inside;
    }

    // Which side of the line from a to b the point p lies on: positive = left, negative = right,
    // zero = on the line. (The z component of the cross product of a→b and a→p.)
    private static double Orientation(GeoPoint a, GeoPoint b, GeoPoint p)
    {
        return (b.Longitude - a.Longitude) * (p.Latitude - a.Latitude)
             - (b.Latitude - a.Latitude) * (p.Longitude - a.Longitude);
    }

    private static int Side(GeoPoint a, GeoPoint b, GeoPoint p)
    {
        double orientation = Orientation(a, b, p);
        if (orientation > Tolerance)
        {
            return 1;
        }
        if (orientation < -Tolerance)
        {
            return -1;
        }
        return 0;
    }

    // p lies on the segment from a to b: on the line, and between the two ends
    private static bool IsOnSegment(GeoPoint a, GeoPoint b, GeoPoint p)
    {
        return Side(a, b, p) == 0
            && p.Longitude >= Math.Min(a.Longitude, b.Longitude) - Tolerance
            && p.Longitude <= Math.Max(a.Longitude, b.Longitude) + Tolerance
            && p.Latitude >= Math.Min(a.Latitude, b.Latitude) - Tolerance
            && p.Latitude <= Math.Max(a.Latitude, b.Latitude) + Tolerance;
    }

    // The segments p1-p2 and q1-q2 cross each other in a point inside both: p1 and p2 lie on
    // opposite sides of q's line, and q1 and q2 on opposite sides of p's line. Touching (an end
    // on the other segment) or running along each other on the same line is not crossing.
    private static bool SegmentsCross(GeoPoint p1, GeoPoint p2, GeoPoint q1, GeoPoint q2)
    {
        return Side(q1, q2, p1) * Side(q1, q2, p2) < 0
            && Side(p1, p2, q1) * Side(p1, p2, q2) < 0;
    }
}
