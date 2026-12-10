namespace CrowdControl.Infrastructure.Persistence.Entities;

// Persistence models for the Event aggregate. They follow the GR diagram one to one, so the
// order of the polygon corners (corner_no) is a real column instead of something the domain
// has to know about. The repository maps them to and from the domain (EventRecordMapping).

/// <summary>Table <c>events</c>. The status (upcoming/active/ended) is derived and not stored.</summary>
public class EventRecord
{
    /// <summary>The event's ID (column id).</summary>
    public Guid Id { get; set; }
    /// <summary>The event's name.</summary>
    public string Name { get; set; } = "";
    /// <summary>When the event starts (UTC).</summary>
    public DateTime StartTime { get; set; }
    /// <summary>When the event ends (UTC).</summary>
    public DateTime EndTime { get; set; }
    /// <summary>The send interval in seconds.</summary>
    public int SendInterval { get; set; }

    /// <summary>The corners of the event's area.</summary>
    public List<EventPerimeterRecord> Perimeter { get; set; } = [];
    /// <summary>The event's zones.</summary>
    public List<ZoneRecord> Zones { get; set; } = [];
}

/// <summary>Table <c>event_perimeters</c>: one row per corner of the event's area.</summary>
public class EventPerimeterRecord : ICornerRecord
{
    /// <summary>The event the corner belongs to.</summary>
    public Guid EventId { get; set; }
    /// <inheritdoc />
    public int CornerNo { get; set; }
    /// <inheritdoc />
    public double Latitude { get; set; }
    /// <inheritdoc />
    public double Longitude { get; set; }
}

/// <summary>Table <c>zones</c>.</summary>
public class ZoneRecord
{
    /// <summary>The zone's ID.</summary>
    public Guid Id { get; set; }
    /// <summary>The event the zone belongs to.</summary>
    public Guid EventId { get; set; }
    /// <summary>The zone's name; unique within the event.</summary>
    public string Name { get; set; } = "";
    /// <summary>The zone's capacity, or null when it has none (ID-27).</summary>
    public int? Capacity { get; set; }

    /// <summary>The corners of the zone's area.</summary>
    public List<ZoneBoundaryRecord> Boundary { get; set; } = [];
}

/// <summary>Table <c>zone_boundaries</c>: one row per corner of the zone's area.</summary>
public class ZoneBoundaryRecord : ICornerRecord
{
    /// <summary>The zone the corner belongs to.</summary>
    public Guid ZoneId { get; set; }
    /// <inheritdoc />
    public int CornerNo { get; set; }
    /// <inheritdoc />
    public double Latitude { get; set; }
    /// <inheritdoc />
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
