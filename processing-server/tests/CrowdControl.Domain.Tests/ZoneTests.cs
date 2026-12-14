namespace CrowdControl.Domain.Tests;

/// <summary>
/// A Zone validates itself on construction (ID-25). The rules that need the event (inside the
/// event's area, a unique name) are tested in EventTests.
/// </summary>
public class ZoneTests
{
    [Fact]
    public void Constructor_ValidValues_KeepsThem()
    {
        Guid id = Guid.NewGuid();
        Boundary boundary = Triangle();

        Zone zone = new Zone(id, "Orange Scene", boundary, 500);

        Assert.Equal(id, zone.Id);
        Assert.Equal("Orange Scene", zone.Name);
        Assert.Same(boundary, zone.Boundary);
        Assert.Equal(500, zone.Capacity);
    }

    [Fact]
    public void Constructor_NoCapacity_GivesNull()
    {
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());

        Assert.Null(zone.Capacity);
    }

    [Fact]
    public void Constructor_EmptyId_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Zone(Guid.Empty, "Orange Scene", Triangle()));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_EmptyName_Throws(string? name)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Zone(Guid.NewGuid(), name!, Triangle()));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Constructor_NoBoundary_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Zone(Guid.NewGuid(), "Orange Scene", null!));
    }

    [Fact]
    public void Constructor_CapacityOfOne_IsAccepted()
    {
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", Triangle(), 1);

        Assert.Equal(1, zone.Capacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_CapacityBelowOne_Throws(int capacity)
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Zone(Guid.NewGuid(), "Orange Scene", Triangle(), capacity));

        Assert.Equal("capacity", exception.ParamName);
    }

    private static Boundary Triangle()
    {
        return new Boundary(new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.860, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.865, Longitude = 9.858 }
        });
    }
}
