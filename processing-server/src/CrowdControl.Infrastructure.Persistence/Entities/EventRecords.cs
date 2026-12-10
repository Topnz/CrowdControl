namespace CrowdControl.Infrastructure.Persistence.Entities;

// Persistence models for the Event aggregate. They follow the GR diagram one to one, so the
// order of the polygon corners (corner_no) is a real column instead of something the domain
// has to know about. The repository maps them to and from the domain (EventRecordMapping).

/// <summary>Table <c>events</c>. The status (upcoming/active/ended) is derived and not stored.</summary>
public class EventRecord
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int SendInterval { get; set; }

    public List<EventPerimeterRecord> Perimeter { get; set; } = [];
    public List<ZoneRecord> Zones { get; set; } = [];
}

/// <summary>Table <c>event_perimeters</c>: one row per corner of the event's area.</summary>
public class EventPerimeterRecord : ICornerRecord
{
    public Guid EventId { get; set; }
    public int CornerNo { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

/// <summary>Table <c>zones</c>.</summary>
public class ZoneRecord
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string Name { get; set; } = "";
    public int? Capacity { get; set; }

    public List<ZoneBoundaryRecord> Boundary { get; set; } = [];
}

/// <summary>Table <c>zone_boundaries</c>: one row per corner of the zone's area.</summary>
public class ZoneBoundaryRecord : ICornerRecord
{
    public Guid ZoneId { get; set; }
    public int CornerNo { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

/// <summary>A numbered corner of a polygon; corners are numbered 0, 1, 2 … in drawing order.</summary>
public interface ICornerRecord
{
    /// <summary>The corner's place in the drawing order, from 0.</summary>
    int CornerNo { get; }
    /// <summary>The corner's latitude.</summary>
    double Latitude { get; set; }
    /// <summary>The corner's longitude.</summary>
    double Longitude { get; set; }
}
