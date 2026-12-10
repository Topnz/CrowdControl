using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CrowdControl.Infrastructure.Persistence.Database;

/// <summary>Stores events in main-db (Persistence:Mode = Database).</summary>
public sealed class EfEventRepository(MainDbContext db) : IEventRepository
{
    /// <summary>Inserts a new event and assigns its ID. Fails for an event that already has an ID.</summary>
    public async Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        eventToSave.AssignId(Guid.CreateVersion7());
        db.Events.Add(eventToSave.ToRecord());
        await SaveChangesAsync(ct);
    }

    /// <summary>
    /// Copies an already saved event onto the stored rows (EventService.EditAsync, AddZoneAsync and
    /// DeleteZoneAsync). Zones are added, updated or, when missing from the event, deleted with
    /// their history (ID-36, see EventRecordMapping.CopyFrom).
    /// </summary>
    public async Task UpdateAsync(Event eventToUpdate, CancellationToken ct)
    {
        EventRecord record = await WithChildren(db.Events)
            .SingleOrDefaultAsync(e => e.Id == eventToUpdate.Id, ct)
            ?? throw new InvalidOperationException($"Event {eventToUpdate.Id} has not been saved.");
        record.CopyFrom(eventToUpdate);
        await SaveChangesAsync(ct);
    }

    private async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                                                   {
                                                       SqlState: PostgresErrorCodes.UniqueViolation,
                                                       ConstraintName: NameAndStartTimeIndex
                                                   })
        {
            // ArgumentException becomes a 400 in EventsController, like the other validation errors
            throw new ArgumentException(DuplicateMessage, "name", exception);
        }
    }

    // The unique index (name, start_time) from EventRecordConfiguration; the alternate key in the GR diagram
    private const string NameAndStartTimeIndex = "ix_events_name_start_time";

    internal const string DuplicateMessage = "An event with this name and start time already exists";

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        List<EventRecord> records = await WithChildren(db.Events.AsNoTracking())
            .Where(e => e.EndTime > now)
            .ToListAsync(ct);

        return records.Select(record => record.ToDomain()).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct)
    {
        List<EventRecord> records = await WithChildren(db.Events.AsNoTracking()).ToListAsync(ct);

        return records.Select(record => record.ToDomain()).ToList();
    }

    /// <inheritdoc />
    public async Task<Event?> GetEventAsync(Guid id)
    {
        EventRecord? record = await WithChildren(db.Events.AsNoTracking())
            .SingleOrDefaultAsync(e => e.Id == id);

        return record?.ToDomain();
    }

    // One DELETE run directly in the database; the cascades on the foreign keys remove the
    // perimeter, zones, zone boundaries and all history of the deleted events
    /// <inheritdoc />
    public Task<int> DeleteEndedBeforeAsync(DateTime cutoff, CancellationToken ct)
    {
        return db.Events.Where(e => e.EndTime < cutoff).ExecuteDeleteAsync(ct);
    }

    // One DELETE run directly in the database, like DeleteEndedBeforeAsync; the cascades remove
    // the event's perimeter, zones, zone boundaries and all its history (ID-35)
    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        int deleted = await db.Events.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    // Split queries, so the corners of the perimeter and of every zone are not multiplied together
    private static IQueryable<EventRecord> WithChildren(IQueryable<EventRecord> events)
    {
        return events
            .Include(e => e.Perimeter)
            .Include(e => e.Zones).ThenInclude(zone => zone.Boundary)
            .AsSplitQuery();
    }
}
