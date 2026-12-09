namespace CrowdControl.Domain;

public class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public int SendInterval { get; private set; }
    public Boundary Perimeter { get; private set; }
    private List<Zone> _zones = [];
    public IReadOnlyList<Zone> Zones => _zones.AsReadOnly();

    public Event(string name, DateTime startTime, DateTime endTime,
        int sendInterval, Boundary perimeter)
    {
        Validate(name, startTime, endTime, sendInterval, perimeter);
        Name = name;
        StartTime = startTime;
        EndTime = endTime;
        SendInterval = sendInterval;
        Perimeter = perimeter;
    }

    /// <summary>
    /// Changes the event's name, time span, send interval and area (ID-33). The ID and the zones
    /// are kept. The same rules as the constructor apply, and nothing is changed if one fails.
    /// </summary>
    public void Update(string name, DateTime startTime, DateTime endTime,
        int sendInterval, Boundary perimeter)
    {
        Validate(name, startTime, endTime, sendInterval, perimeter);
        // The zones must stay inside the event's area (ID-25). "area" is the field's name in the
        // JSON, so the 400 points at the right field.
        if (_zones.Any(zone => !perimeter.Contains(zone.Boundary)))
        {
            throw new ArgumentException("The new area must contain all of the event's zones", "area");
        }
        Name = name;
        StartTime = startTime;
        EndTime = endTime;
        SendInterval = sendInterval;
        Perimeter = perimeter;
    }

    private static void Validate(string name, DateTime startTime, DateTime endTime,
        int sendInterval, Boundary perimeter)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Event name must not be empty", nameof(name));
        }
        if (endTime <= startTime)
        {
            throw new ArgumentException("End time must be after start time", nameof(endTime));
        }
        if (sendInterval <= 0)
        {
            throw new ArgumentException("Send interval must be greater than 0", nameof(sendInterval));
        }
        ArgumentNullException.ThrowIfNull(perimeter);
    }

    public void AssignId(Guid id)
    {
        if (Id != Guid.Empty)
        {
            throw new InvalidOperationException("Id has already been assigned");
        }
        Id = id;
    }
    
    /// <summary>
    /// Adds a zone to the event (ID-25). The zone must lie inside the event's area (touching the
    /// edge is allowed), and its name must be unique within the event, ignoring case. Zones may
    /// overlap each other. Throws <see cref="ArgumentException"/> with ParamName "area" or "name",
    /// the fields' names in the JSON, so the 400 points at the right field.
    /// </summary>
    public void AddZone(Zone zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        if (!Perimeter.Contains(zone.Boundary))
        {
            throw new ArgumentException("The zone must lie inside the event's area", "area");
        }
        // The snapshot identifies zones by name (ZoneCount.Name), so two zones with the same name
        // could not be told apart on the dashboard
        if (_zones.Any(existing => string.Equals(existing.Name, zone.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"The event already has a zone named \"{zone.Name}\"", "name");
        }

        _zones.Add(zone);
    }

    /// <summary>
    /// Replaces the zone with the same ID (ID-34), with the same rules as <see cref="AddZone"/>;
    /// the zone may keep its own name.
    /// </summary>
    /// <returns>False if the event has no zone with that ID.</returns>
    public bool EditZone(Zone zone)
    {
        ArgumentNullException.ThrowIfNull(zone);

        int index = _zones.FindIndex(existing => existing.Id == zone.Id);
        if (index < 0)
        {
            return false;
        }

        if (!Perimeter.Contains(zone.Boundary))
        {
            throw new ArgumentException("The zone must lie inside the event's area", "area");
        }
        if (_zones.Any(existing => existing.Id != zone.Id
                                   && string.Equals(existing.Name, zone.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"The event already has a zone named \"{zone.Name}\"", "name");
        }

        _zones[index] = zone;
        return true;
    }

    /// <summary>
    /// Removes a zone from the event (ID-36). Its name can be used for a new zone afterwards.
    /// </summary>
    /// <returns>True if the zone was removed, false if the event has no zone with that ID.</returns>
    public bool RemoveZone(Guid zoneId)
    {
        return _zones.RemoveAll(zone => zone.Id == zoneId) > 0;
    }
}