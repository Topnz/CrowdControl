using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CrowdControl.Infrastructure.Persistence.Configurations;

// History entries are weak entities: their key is the owner's key + timestamp (GR diagram).
// They are mapped directly from the domain; EF Core binds the constructor parameters by name.

/// <summary>Table history_entries, keyed by the event and the timestamp.</summary>
public class HistoryEntryConfiguration : IEntityTypeConfiguration<HistoryEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HistoryEntry> builder)
    {
        builder.ToTable("history_entries");
        builder.HasKey(entry => new { entry.EventId, entry.Timestamp });

        builder.HasOne<EventRecord>()
            .WithMany()
            .HasForeignKey(entry => entry.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // ID-39 deletes entries older than 24 months; the key starts with event_id, so it does
        // not help that query
        builder.HasIndex(entry => entry.Timestamp);
    }
}

/// <summary>Table zone_history_entries, keyed by the zone and the timestamp.</summary>
public class ZoneHistoryEntryConfiguration : IEntityTypeConfiguration<ZoneHistoryEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ZoneHistoryEntry> builder)
    {
        builder.ToTable("zone_history_entries");
        builder.HasKey(entry => new { entry.ZoneId, entry.Timestamp });

        builder.HasOne<ZoneRecord>()
            .WithMany()
            .HasForeignKey(entry => entry.ZoneId)
            .HasConstraintName("fk_zone_history_entries_zones_zone_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(entry => entry.Timestamp);
    }
}
