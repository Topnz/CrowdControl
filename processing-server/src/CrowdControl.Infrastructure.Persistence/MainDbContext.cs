using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence;

/// <summary>
/// main-db, following the GR diagram: organizers, events, event_perimeters, zones,
/// zone_boundaries, history_entries and zone_history_entries.
/// </summary>
public class MainDbContext(DbContextOptions<MainDbContext> options) : DbContext(options)
{
    /// <summary>Table organizers.</summary>
    public DbSet<Organizer> Organizers => Set<Organizer>();
    /// <summary>Table events, with their area and zones.</summary>
    public DbSet<EventRecord> Events => Set<EventRecord>();
    /// <summary>Table history_entries.</summary>
    public DbSet<HistoryEntry> HistoryEntries => Set<HistoryEntry>();
    /// <summary>Table zone_history_entries.</summary>
    public DbSet<ZoneHistoryEntry> ZoneHistoryEntries => Set<ZoneHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Finds all IEntityTypeConfiguration<T> in Configurations/
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MainDbContext).Assembly);
    }
}
