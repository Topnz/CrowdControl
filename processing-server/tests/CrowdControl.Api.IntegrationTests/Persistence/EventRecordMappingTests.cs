using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// The Event aggregate is stored as records that follow the GR diagram. The corners keep their
/// drawing order through corner_no, and zones keep their ID (zoneIds from ingestion-server).
/// </summary>
public class EventRecordMappingTests
{
    private static readonly DateTime Start = new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ToRecord_ThenToDomain_GivesTheSameEvent()
    {
        Event original = CreateEvent(Square(0));
        original.AssignId(Guid.NewGuid());
        Zone zone = new Zone(Guid.NewGuid(), "Scene A", ZoneSquare(), 500);
        original.AddZone(zone);

        Event restored = original.ToRecord().ToDomain();

        Assert.Equal(original.Id, restored.Id);
        Assert.Equal(original.Name, restored.Name);
        Assert.Equal(original.StartTime, restored.StartTime);
        Assert.Equal(original.EndTime, restored.EndTime);
        Assert.Equal(original.SendInterval, restored.SendInterval);
        AssertSamePoints(original.Perimeter, restored.Perimeter);
        Zone restoredZone = Assert.Single(restored.Zones);
        Assert.Equal(zone.Id, restoredZone.Id);
        Assert.Equal("Scene A", restoredZone.Name);
        Assert.Equal(500, restoredZone.Capacity);
        AssertSamePoints(zone.Boundary, restoredZone.Boundary);
    }

    [Fact]
    public void ToRecord_NumbersCornersInDrawingOrder()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());

        EventRecord record = source.ToRecord();

        Assert.Equal([0, 1, 2, 3], record.Perimeter.Select(corner => corner.CornerNo));
        Assert.All(record.Perimeter, corner => Assert.Equal(source.Id, corner.EventId));
    }

    [Fact]
    public void ToDomain_CornersStoredOutOfOrder_AreReadInCornerOrder()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());
        EventRecord record = source.ToRecord();
        record.Perimeter.Reverse();

        AssertSamePoints(source.Perimeter, record.ToDomain().Perimeter);
    }

    [Fact]
    public void CopyFrom_FewerCorners_UpdatesTheFirstCornersInPlaceAndRemovesTheRest()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());
        EventRecord record = source.ToRecord();
        EventPerimeterRecord firstCorner = record.Perimeter[0];

        Event edited = CreateEvent(Triangle());
        edited.AssignId(source.Id);
        record.CopyFrom(edited);

        Assert.Equal(3, record.Perimeter.Count);
        // The same object, so EF Core updates the row instead of deleting and inserting its key
        Assert.Same(firstCorner, record.Perimeter[0]);
        AssertSamePoints(edited.Perimeter, record.ToDomain().Perimeter);
    }

    // ID-36: a zone removed from the event is removed from the record, so EF Core deletes it (and
    // ON DELETE CASCADE its boundary and history). Before ID-36 the stored zone was kept.
    [Fact]
    public void CopyFrom_ZoneRemovedFromTheEvent_RemovesOnlyThatZoneRecord()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());
        Zone removed = new Zone(Guid.NewGuid(), "Scene A", ZoneSquare());
        Zone kept = new Zone(Guid.NewGuid(), "Scene B", ZoneSquare());
        source.AddZone(removed);
        source.AddZone(kept);
        EventRecord record = source.ToRecord();

        source.RemoveZone(removed.Id);
        record.CopyFrom(source);

        ZoneRecord keptRecord = Assert.Single(record.Zones);
        Assert.Equal(kept.Id, keptRecord.Id);
        Assert.Equal("Scene B", keptRecord.Name);
    }

    [Fact]
    public void CopyFrom_EventWithItsZones_KeepsEveryZoneRecord()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());
        source.AddZone(new Zone(Guid.NewGuid(), "Scene A", ZoneSquare()));
        source.AddZone(new Zone(Guid.NewGuid(), "Scene B", ZoneSquare()));
        EventRecord record = source.ToRecord();
        List<ZoneRecord> before = record.Zones.ToList();

        record.CopyFrom(source);

        // The same record objects, so EF Core updates the rows instead of deleting and inserting them
        Assert.Equal(before, record.Zones);
    }

    // ID-34: an edited zone keeps its record (and so its history, by zone_id); name, capacity and
    // corners are updated in place
    [Fact]
    public void CopyFrom_ZoneEdited_UpdatesTheSameZoneRecord()
    {
        Event source = CreateEvent(Square(0));
        source.AssignId(Guid.NewGuid());
        Zone zone = new Zone(Guid.NewGuid(), "Scene A", ZoneSquare());
        source.AddZone(zone);
        EventRecord record = source.ToRecord();
        ZoneRecord before = Assert.Single(record.Zones);

        Boundary smaller = new Boundary(ZoneSquare().GeoPoints.Take(3));
        source.EditZone(new Zone(zone.Id, "Arena", smaller, 500));
        record.CopyFrom(source);

        ZoneRecord after = Assert.Single(record.Zones);
        Assert.Same(before, after);
        Assert.Equal("Arena", after.Name);
        Assert.Equal(500, after.Capacity);
        Assert.Equal(3, after.Boundary.Count);
    }

    private static Event CreateEvent(Boundary perimeter) =>
        new Event("Roskilde", Start, Start.AddHours(12), 10, perimeter);

    private static Boundary Square(double offset) => new Boundary(
    [
        new GeoPoint { Latitude = 55 + offset, Longitude = 12 + offset },
        new GeoPoint { Latitude = 55 + offset, Longitude = 12.01 + offset },
        new GeoPoint { Latitude = 55.01 + offset, Longitude = 12.01 + offset },
        new GeoPoint { Latitude = 55.01 + offset, Longitude = 12 + offset }
    ]);

    // Inside Square(0), since Event.AddZone rejects a zone outside the event's area
    private static Boundary ZoneSquare() => new Boundary(
    [
        new GeoPoint { Latitude = 55.002, Longitude = 12.002 },
        new GeoPoint { Latitude = 55.002, Longitude = 12.005 },
        new GeoPoint { Latitude = 55.005, Longitude = 12.005 },
        new GeoPoint { Latitude = 55.005, Longitude = 12.002 }
    ]);

    private static Boundary Triangle() => new Boundary(
    [
        new GeoPoint { Latitude = 56, Longitude = 10 },
        new GeoPoint { Latitude = 56, Longitude = 10.01 },
        new GeoPoint { Latitude = 56.01, Longitude = 10 }
    ]);

    private static void AssertSamePoints(Boundary expected, Boundary actual)
    {
        Assert.Equal(
            expected.GeoPoints.Select(point => (point.Latitude, point.Longitude)),
            actual.GeoPoints.Select(point => (point.Latitude, point.Longitude)));
    }
}
