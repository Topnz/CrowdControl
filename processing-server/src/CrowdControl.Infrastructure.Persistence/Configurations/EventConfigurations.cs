using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CrowdControl.Infrastructure.Persistence.Configurations;

// The tables of the Event aggregate, as in the GR diagram. Column names come from
// UseSnakeCaseNamingConvention (e.g. StartTime -> start_time, EventId -> event_id).
// Event -> Zone, Perimeter and Boundary are compositions, so deleting the owner cascades.

/// <summary>Table events.</summary>
public class EventRecordConfiguration : IEntityTypeConfiguration<EventRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EventRecord> builder)
    {
        builder.ToTable("events");
        builder.HasKey(e => e.Id);
        // The repository gives the ID (Guid.CreateVersion7) before saving
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Name).IsRequired();

        // Alternate key (name, start_time) from the EER diagram. A unique index instead of
        // HasAlternateKey, because EF Core never lets alternate key values change, and the
        // organizer can edit both name and start time (ID-33).
        builder.HasIndex(e => new { e.Name, e.StartTime }).IsUnique();

        builder.HasMany(e => e.Perimeter)
            .WithOne()
            .HasForeignKey(corner => corner.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Zones)
            .WithOne()
            .HasForeignKey(zone => zone.EventId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Table event_perimeters, keyed by the event and the corner number.</summary>
public class EventPerimeterRecordConfiguration : IEntityTypeConfiguration<EventPerimeterRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EventPerimeterRecord> builder)
    {
        builder.ToTable("event_perimeters");
        builder.HasKey(corner => new { corner.EventId, corner.CornerNo });
        builder.Property(corner => corner.CornerNo).ValueGeneratedNever();
    }
}

/// <summary>Table zones, with a unique name per event.</summary>
public class ZoneRecordConfiguration : IEntityTypeConfiguration<ZoneRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ZoneRecord> builder)
    {
        builder.ToTable("zones");
        builder.HasKey(zone => zone.Id);
        // The domain gives the ID when the zone is created
        builder.Property(zone => zone.Id).ValueGeneratedNever();
        builder.Property(zone => zone.Name).IsRequired();

        // Alternate key (event_id, name): two zones in the same event cannot share a name
        builder.HasIndex(zone => new { zone.EventId, zone.Name }).IsUnique();

        builder.HasMany(zone => zone.Boundary)
            .WithOne()
            .HasForeignKey(corner => corner.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Table zone_boundaries, keyed by the zone and the corner number.</summary>
public class ZoneBoundaryRecordConfiguration : IEntityTypeConfiguration<ZoneBoundaryRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ZoneBoundaryRecord> builder)
    {
        builder.ToTable("zone_boundaries");
        builder.HasKey(corner => new { corner.ZoneId, corner.CornerNo });
        builder.Property(corner => corner.CornerNo).ValueGeneratedNever();
    }
}
