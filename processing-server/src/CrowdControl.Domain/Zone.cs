namespace CrowdControl.Domain;

public class Zone
{
    // Given when the zone is created, so ingestion-server can send it in zoneIds. Set with an
    // object initializer when a stored zone is read back.
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public string Name { get; set; }
    public int? Capacity { get; set; } // null when the zone has no capacity

    public Boundary Boundary {get; set;}
}
