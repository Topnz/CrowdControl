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

    // 1 second is the smallest send interval the domain allows (the dashboard's 10 s minimum is a UI choice)
    [Fact]
    public void Constructor_SendIntervalOfOne_IsAccepted()
    {
        Event newEvent = new Event("Roskilde", Start, End, 1, Triangle());

        Assert.Equal(1, newEvent.SendInterval);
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
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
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

    // --- AddZone (ID-25) ---

    [Fact]
    public void AddZone_ZoneInsideTheArea_IsAdded()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone zone = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());

        existingEvent.AddZone(zone);

        Assert.Same(zone, Assert.Single(existingEvent.Zones));
    }

    // Touching counts as inside, so a zone may cover the whole event
    [Fact]
    public void AddZone_ZoneIsTheWholeArea_IsAdded()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());

        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Hele pladsen", Square()));

        Assert.Single(existingEvent.Zones);
    }

    [Fact]
    public void AddZone_ZoneOutsideTheArea_ThrowsWithAreaAndAddsNothing()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone outside = new Zone(Guid.NewGuid(), "Parkering", TriangleNorthOfTheSquare());

        ArgumentException exception = Assert.Throws<ArgumentException>(() => existingEvent.AddZone(outside));

        Assert.Equal("area", exception.ParamName);
        Assert.Empty(existingEvent.Zones);
    }

    [Theory]
    [InlineData("Orange Scene")]
    [InlineData("orange scene")]
    [InlineData("ORANGE SCENE")]
    public void AddZone_NameAlreadyUsedIgnoringCase_ThrowsWithName(string duplicateName)
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", Triangle()));

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.AddZone(new Zone(Guid.NewGuid(), duplicateName, Triangle())));

        Assert.Equal("name", exception.ParamName);
        Assert.Single(existingEvent.Zones);
    }

    // Decision 3 in ID-25: zones may overlap, e.g. a section inside a larger zone
    [Fact]
    public void AddZone_OverlappingZones_AreBothAdded()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());

        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Hele pladsen", Square()));
        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", Triangle()));

        Assert.Equal(2, existingEvent.Zones.Count);
    }

    [Fact]
    public void AddZone_Null_Throws()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());

        Assert.Throws<ArgumentNullException>(() => existingEvent.AddZone(null!));
    }

    // The zones must stay inside the event's area when the area is changed
    [Fact]
    public void Update_NewAreaLeavesAZoneOutside_ThrowsWithAreaAndChangesNothing()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", Triangle()));
        Boundary oldPerimeter = existingEvent.Perimeter;

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.Update("Renamed", Start, End, 10, TriangleNorthOfTheSquare()));

        Assert.Equal("area", exception.ParamName);
        Assert.Equal("Roskilde", existingEvent.Name);
        Assert.Same(oldPerimeter, existingEvent.Perimeter);
    }

    // --- RemoveZone (ID-36) ---

    [Fact]
    public void RemoveZone_ExistingZone_RemovesOnlyThatZone()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone removed = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        Zone kept = new Zone(Guid.NewGuid(), "Hele pladsen", Square());
        existingEvent.AddZone(removed);
        existingEvent.AddZone(kept);

        bool result = existingEvent.RemoveZone(removed.Id);

        Assert.True(result);
        Assert.Same(kept, Assert.Single(existingEvent.Zones));
    }

    [Fact]
    public void RemoveZone_UnknownId_ReturnsFalseAndKeepsTheZones()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", Triangle()));

        bool result = existingEvent.RemoveZone(Guid.NewGuid());

        Assert.False(result);
        Assert.Single(existingEvent.Zones);
    }

    [Fact]
    public void RemoveZone_ThenAddZoneWithTheSameName_IsAllowed()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone first = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(first);
        existingEvent.RemoveZone(first.Id);

        Zone again = new Zone(Guid.NewGuid(), "orange scene", Triangle());
        existingEvent.AddZone(again);

        Assert.Same(again, Assert.Single(existingEvent.Zones));
    }

    // --- EditZone (ID-34) ---

    [Fact]
    public void EditZone_NewNameAreaAndCapacity_ReplacesTheZoneKeepingItsId()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone original = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(original);
        Zone edited = new Zone(original.Id, "Arena", Square(), 500);

        bool result = existingEvent.EditZone(edited);

        Assert.True(result);
        Assert.Same(edited, Assert.Single(existingEvent.Zones));
    }

    // The zone itself does not block its own name, also with other casing
    [Fact]
    public void EditZone_SameNameInOtherCase_IsAllowed()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone original = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(original);

        existingEvent.EditZone(new Zone(original.Id, "ORANGE SCENE", Triangle(), 100));

        Assert.Equal("ORANGE SCENE", Assert.Single(existingEvent.Zones).Name);
    }

    [Fact]
    public void EditZone_NameOfAnotherZone_ThrowsWithNameAndChangesNothing()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone edited = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(edited);
        existingEvent.AddZone(new Zone(Guid.NewGuid(), "Arena", Triangle()));

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.EditZone(new Zone(edited.Id, "arena", Triangle())));

        Assert.Equal("name", exception.ParamName);
        Assert.Same(edited, existingEvent.Zones[0]);
    }

    [Fact]
    public void EditZone_AreaOutsideTheEvent_ThrowsWithAreaAndChangesNothing()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone edited = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(edited);

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => existingEvent.EditZone(new Zone(edited.Id, "Orange Scene", TriangleNorthOfTheSquare())));

        Assert.Equal("area", exception.ParamName);
        Assert.Same(edited, Assert.Single(existingEvent.Zones));
    }

    [Fact]
    public void EditZone_UnknownId_ReturnsFalseAndKeepsTheZones()
    {
        Event existingEvent = new Event("Roskilde", Start, End, 10, Square());
        Zone kept = new Zone(Guid.NewGuid(), "Orange Scene", Triangle());
        existingEvent.AddZone(kept);

        bool result = existingEvent.EditZone(new Zone(Guid.NewGuid(), "Arena", Triangle()));

        Assert.False(result);
        Assert.Same(kept, Assert.Single(existingEvent.Zones));
    }

    // Lies north of Square(), so it does not overlap it
    private static Boundary TriangleNorthOfTheSquare()
    {
        return new Boundary(new List<GeoPoint>
        {
            new GeoPoint { Latitude = 55.870, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.875, Longitude = 9.850 },
            new GeoPoint { Latitude = 55.875, Longitude = 9.858 }
        });
    }

    // Contains Triangle()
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
