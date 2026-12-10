namespace CrowdControl.Domain;

/// <summary>
/// A named part of an event's area, e.g. "Bøgescenen Sektion A" (ID-25). A zone validates itself
/// on construction and never changes afterwards. The rules that need the event (inside the
/// event's area, a unique name) are checked by <see cref="Event.AddZone"/>.
/// </summary>
public class Zone
{
    /// <summary>The zone's ID.</summary>
    public Guid Id { get; }
    /// <summary>The zone's name.</summary>
    public string Name { get; }
    /// <summary>The zone's area.</summary>
    public Boundary Boundary { get; }

    /// <summary>The maximum number of participants, or null when the zone has no capacity (ID-27).</summary>
    public int? Capacity { get; }

    /// <summary>
    /// Creates a zone; throws ArgumentException for an empty ID or name or a capacity below 1.
    /// </summary>
    /// <param name="id">The zone's ID. EventService gives it when the zone is created (Guid.CreateVersion7()).</param>
    /// <param name="name">The zone's name; must not be empty.</param>
    /// <param name="boundary">The zone's area.</param>
    /// <param name="capacity">The maximum number of participants (at least 1), or null for none.</param>
    public Zone(Guid id, string name, Boundary boundary, int? capacity = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Zone ID must not be empty", nameof(id));
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Zone name must not be empty", nameof(name));
        }
        ArgumentNullException.ThrowIfNull(boundary);
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be at least 1");
        }

        Id = id;
        Name = name;
        Boundary = boundary;
        Capacity = capacity;
    }
}
