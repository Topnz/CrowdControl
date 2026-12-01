namespace CrowdControl.Domain.Tests;

/// <summary>
/// A Boundary is a polygon with at least 3 corners, validated on construction.
/// </summary>
public class BoundaryTests
{
    [Fact]
    public void Constructor_ThreePoints_KeepsPointsInOrder()
    {
        List<GeoPoint> points = Points(3);

        Boundary boundary = new Boundary(points);

        Assert.Equal(points, boundary.GeoPoints);
    }

    [Fact]
    public void Constructor_TwoPoints_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Boundary(Points(2)));
    }

    [Fact]
    public void Constructor_NullPoint_Throws()
    {
        List<GeoPoint> points = Points(3);
        points[1] = null!;

        Assert.Throws<ArgumentException>(() => new Boundary(points));
    }

    [Fact]
    public void Constructor_NoPoints_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Boundary(null!));
    }

    // The boundary keeps its own copy, so changing the caller's list afterwards does not change it
    [Fact]
    public void Constructor_CallerChangesListAfterwards_BoundaryIsUnchanged()
    {
        List<GeoPoint> points = Points(3);
        Boundary boundary = new Boundary(points);

        points.Clear();

        Assert.Equal(3, boundary.GeoPoints.Count);
    }

    // --- Contains(GeoPoint): the rule for "the position lies in the zone" (ID-25) ---

    // Corners clicked in the "wrong" order: the edges (0,0)–(10,10) and (10,0)–(0,10) cross in the middle
    [Fact]
    public void Constructor_BowTie_ThrowsWithArea()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Boundary([Point(0, 0), Point(10, 10), Point(10, 0), Point(0, 10)]));

        Assert.Equal("area", exception.ParamName);
    }

    // The last two edges (to the fifth corner and back to the first) cross the edge on the right
    [Fact]
    public void Constructor_FiveCornersWhereTheLastEdgesCross_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new Boundary([Point(0, 0), Point(0, 10), Point(10, 10), Point(10, 0), Point(5, 15)]));
    }

    [Fact]
    public void Constructor_SameCornersInTheRightOrder_IsAccepted()
    {
        Boundary square = new Boundary([Point(0, 0), Point(10, 0), Point(10, 10), Point(0, 10)]);

        Assert.Equal(4, square.GeoPoints.Count);
    }

    // Concave is fine: the L has a corner pointing inwards, but no edges cross
    [Fact]
    public void Constructor_LShape_IsAccepted()
    {
        Assert.Equal(6, LShape().GeoPoints.Count);
    }

    [Fact]
    public void ContainsPoint_Inside_IsTrue()
    {
        Assert.True(Square(0, 10).Contains(Point(5, 5)));
    }

    [Fact]
    public void ContainsPoint_Outside_IsFalse()
    {
        Assert.False(Square(0, 10).Contains(Point(15, 5)));
    }

    // Touching counts as inside: a point on an edge or on a corner
    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 10)]
    [InlineData(10, 10)]
    [InlineData(0, 0)]
    public void ContainsPoint_OnEdgeOrCorner_IsTrue(double latitude, double longitude)
    {
        Assert.True(Square(0, 10).Contains(Point(latitude, longitude)));
    }

    [Fact]
    public void ContainsPoint_InTheMissingCornerOfAnL_IsFalse()
    {
        Assert.False(LShape().Contains(Point(7, 7)));
    }

    // --- Contains(Boundary): a zone inside the event's area (ID-25, decision 2) ---

    [Fact]
    public void ContainsBoundary_SmallerSquareInside_IsTrue()
    {
        Assert.True(Square(0, 10).Contains(Square(2, 8)));
    }

    [Fact]
    public void ContainsBoundary_OneCornerOutside_IsFalse()
    {
        Boundary sticksOut = new Boundary([Point(2, 2), Point(2, 8), Point(12, 8), Point(8, 2)]);

        Assert.False(Square(0, 10).Contains(sticksOut));
    }

    // The reason for the edge check: all three corners lie inside the L, but the edge from
    // (4, 9) to (9, 4) cuts across the missing upper-right corner
    [Fact]
    public void ContainsBoundary_AllCornersInsideButAnEdgeCrossesOutOfAnL_IsFalse()
    {
        Boundary acrossTheGap = new Boundary([Point(1, 1), Point(4, 9), Point(9, 4)]);

        Assert.True(LShape().Contains(Point(4, 9)));
        Assert.True(LShape().Contains(Point(9, 4)));
        Assert.False(LShape().Contains(acrossTheGap));
    }

    [Fact]
    public void ContainsBoundary_ZoneInTheBottomStripOfAnL_IsTrue()
    {
        Assert.True(LShape().Contains(new Boundary([Point(1, 1), Point(1, 9), Point(4, 9), Point(4, 1)])));
    }

    // Touching counts as inside: a zone may be the whole event, or run along the event's edge
    [Fact]
    public void ContainsBoundary_ExactCopy_IsTrue()
    {
        Assert.True(Square(0, 10).Contains(Square(0, 10)));
    }

    [Fact]
    public void ContainsBoundary_ZoneAlongTheEdgeInTheCorner_IsTrue()
    {
        Assert.True(Square(0, 10).Contains(Square(0, 5)));
    }

    [Fact]
    public void ContainsBoundary_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Square(0, 10).Contains((Boundary)null!));
    }

    private static GeoPoint Point(double latitude, double longitude)
    {
        return new GeoPoint { Latitude = latitude, Longitude = longitude };
    }

    private static Boundary Square(double min, double max)
    {
        return new Boundary([Point(min, min), Point(min, max), Point(max, max), Point(max, min)]);
    }

    // An L: the bottom strip (latitude 0–5, longitude 0–10) plus the left column
    // (latitude 5–10, longitude 0–5). The upper-right square (5–10, 5–10) is missing.
    private static Boundary LShape()
    {
        return new Boundary([Point(0, 0), Point(0, 10), Point(5, 10), Point(5, 5), Point(10, 5), Point(10, 0)]);
    }

    private static List<GeoPoint> Points(int count)
    {
        List<GeoPoint> points = new List<GeoPoint>();
        for (int i = 0; i < count; i++)
        {
            points.Add(new GeoPoint { Latitude = 55.86 + i * 0.001, Longitude = 9.85 + (i % 2) * 0.001 });
        }
        return points;
    }
}
