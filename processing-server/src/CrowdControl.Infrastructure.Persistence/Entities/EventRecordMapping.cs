using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.Entities;

/// <summary>Maps the Event aggregate between the domain and the persistence records.</summary>
public static class EventRecordMapping
{
    public static EventRecord ToRecord(this Event source)
    {
        EventRecord record = new EventRecord { Id = source.Id };
        record.CopyFrom(source);
        return record;
    }

    /// <summary>
    /// Copies the domain event onto a record (new or loaded). Corners are updated in place by
    /// their number, so EF Core updates the rows instead of deleting and inserting the same key.
    /// Zones are added or updated by ID. Zones missing from the domain event are kept: deleting
    /// zones is a separate use case (ID-36), and deleting a zone also deletes its history.
    /// </summary>
    public static void CopyFrom(this EventRecord record, Event source)
    {
        record.Name = source.Name;
        record.StartTime = source.StartTime;
        record.EndTime = source.EndTime;
        record.SendInterval = source.SendInterval;

        SyncCorners(record.Perimeter, source.Perimeter.GeoPoints,
            cornerNo => new EventPerimeterRecord { EventId = record.Id, CornerNo = cornerNo });

        foreach (Zone zone in source.Zones)
        {
            ZoneRecord? zoneRecord = record.Zones.Find(existing => existing.Id == zone.Id);
            if (zoneRecord == null)
            {
                zoneRecord = new ZoneRecord { Id = zone.Id, EventId = record.Id };
                record.Zones.Add(zoneRecord);
            }

            zoneRecord.Name = zone.Name;
            zoneRecord.Capacity = zone.Capacity;
            SyncCorners(zoneRecord.Boundary, zone.Boundary.GeoPoints,
                cornerNo => new ZoneBoundaryRecord { ZoneId = zoneRecord.Id, CornerNo = cornerNo });
        }
    }

    public static Event ToDomain(this EventRecord record)
    {
        Event result = new Event(record.Name, record.StartTime, record.EndTime, record.SendInterval,
            ToBoundary(record.Perimeter));
        result.AssignId(record.Id);

        foreach (ZoneRecord zone in record.Zones)
        {
            result.AddZone(new Zone
            {
                Id = zone.Id,
                Name = zone.Name,
                Capacity = zone.Capacity,
                Boundary = ToBoundary(zone.Boundary)
            });
        }
        return result;
    }

    private static Boundary ToBoundary(IEnumerable<ICornerRecord> corners)
    {
        return new Boundary(corners
            .OrderBy(corner => corner.CornerNo)
            .Select(corner => new GeoPoint { Latitude = corner.Latitude, Longitude = corner.Longitude }));
    }

    // Makes the stored corners match the points: corner i gets point i, extra points become new
    // corners, and surplus corners are removed (EF Core deletes them as orphans).
    private static void SyncCorners<TCorner>(List<TCorner> corners, IReadOnlyList<GeoPoint> points,
        Func<int, TCorner> create)
        where TCorner : ICornerRecord
    {
        corners.Sort((a, b) => a.CornerNo.CompareTo(b.CornerNo));

        for (int i = 0; i < points.Count; i++)
        {
            if (i == corners.Count)
            {
                corners.Add(create(i));
            }
            corners[i].Latitude = points[i].Latitude;
            corners[i].Longitude = points[i].Longitude;
        }

        if (corners.Count > points.Count)
        {
            corners.RemoveRange(points.Count, corners.Count - points.Count);
        }
    }
}
