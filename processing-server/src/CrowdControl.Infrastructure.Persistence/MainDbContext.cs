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
    public DbSet<Organizer> Organizers => Set<Organizer>();
    public DbSet<EventRecord> Events => Set<EventRecord>();
    public DbSet<HistoryEntry> HistoryEntries => Set<HistoryEntry>();
    public DbSet<ZoneHistoryEntry> ZoneHistoryEntries => Set<ZoneHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Finds all IEntityTypeConfiguration<T> in Configurations/
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MainDbContext).Assembly);
    }
}
