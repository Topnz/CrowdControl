namespace CrowdControl.Domain.Tests;

/// <summary>
/// An Event validates itself on construction (ID-13), so an invalid event can never exist.
/// </summary>
public class EventTests
{
    private static readonly DateTime Start = new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = Start.AddHours(12);

    [Fact]
    public void Constructor_ValidValues_CreatesEventWithoutId()
    {
        Event newEvent = new Event("Roskilde", Start, End, 10, Triangle());

        Assert.Equal("Roskilde", newEvent.Name);
        Assert.Equal(Start, newEvent.StartTime);
        Assert.Equal(End, newEvent.EndTime);
        Assert.Equal(10, newEvent.SendInterval);
        Assert.Equal(3, newEvent.Perimeter.GeoPoints.Count);
        Assert.Empty(newEvent.Zones);
        // The repository assigns the ID when the event is saved
        Assert.Equal(Guid.Empty, newEvent.Id);
    }

    [Fact]
    public void Constructor_EndBeforeStart_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Event("Roskilde", Start, Start.AddHours(-1), 10, Triangle()));

        Assert.Equal("endTime", exception.ParamName);
    }

    [Fact]
    public void Constructor_EndEqualToStart_Throws()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Event("Roskilde", Start, Start, 10, Triangle()));

        Assert.Equal("endTime", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_EmptyName_Throws(string? name)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Event(name!, Start, End, 10, Triangle()));

        Assert.Equal("name", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_SendIntervalBelowOne_Throws(int sendInterval)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new Event("Roskilde", Start, End, sendInterval, Triangle()));

        Assert.Equal("sendInterval", exception.ParamName);
    }

    [Fact]
    public void Constructor_NoPerimeter_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Event("Roskilde", Start, End, 10, null!));
    }

    [Fact]
    public void AssignId_FirstTime_SetsId()
    {
        Event newEvent = new Event("Roskilde", Start, End, 10, Triangle());
        Guid id = Guid.NewGuid();

        newEvent.AssignId(id);

        Assert.Equal(id, newEvent.Id);
    }

    [Fact]
    public void AssignId_Twice_Throws()
    {
        Event newEvent = new Event("Roskilde", Start, End, 10, Triangle());
        newEvent.AssignId(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => newEvent.AssignId(Guid.NewGuid()));
    }

    [Fact]
    public void Update_ValidValues_ChangesDetailsAndKeepsIdAndZones()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Triangle());
        Guid id = Guid.NewGuid();
        existingEvent.AssignId(id);
        Zone zone = new Zone { Name = "Orange Scene", Boundary = Triangle() };
        existingEvent.AddZone(zone);
        Boundary newPerimeter = Square();

        existingEvent.Update("Roskilde 2026", Start.AddDays(1), End.AddDays(1), 30, newPerimeter);

        Assert.Equal("Roskilde 2026", existingEvent.Name);
        Assert.Equal(Start.AddDays(1), existingEvent.StartTime);
        Assert.Equal(End.AddDays(1), existingEvent.EndTime);
        Assert.Equal(30, existingEvent.SendInterval);
        Assert.Same(newPerimeter, existingEvent.Perimeter);
        Assert.Equal(id, existingEvent.Id);
        Assert.Same(zone, Assert.Single(existingEvent.Zones));
    }

    // Validation happens before anything is assigned, so a failed update leaves the event as it was
    [Fact]
    public void Update_EndBeforeStart_ThrowsAndChangesNothing()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Triangle());

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.Update("Renamed", Start, Start.AddHours(-1), 30, Square()));

        Assert.Equal("endTime", exception.ParamName);
        Assert.Equal("Roskilde", existingEvent.Name);
        Assert.Equal(End, existingEvent.EndTime);
        Assert.Equal(10, existingEvent.SendInterval);
        Assert.Equal(3, existingEvent.Perimeter.GeoPoints.Count);
    }

    [Fact]
    public void Update_EmptyName_Throws()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Triangle());

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.Update(" ", Start, End, 10, Triangle()));

        Assert.Equal("name", exception.ParamName);
    }

    private static Boundary Square()
    {
        return new Boundary(new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.859, Longitude = 9.849 },
            new GeoPoint { Latitude = 55.866, Longitude = 9.849 },
            new GeoPoint { Latitude = 55.866, Longitude = 9.859 },
            new GeoPoint { Latitude = 55.859, Longitude = 9.859 }
        });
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
