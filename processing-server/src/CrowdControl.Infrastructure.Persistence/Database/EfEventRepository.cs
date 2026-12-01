using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CrowdControl.Infrastructure.Persistence.Database;

/// <summary>Stores events in main-db (Persistence:Mode = Database).</summary>
public sealed class EfEventRepository(MainDbContext db) : IEventRepository
{
    /// <summary>
    /// A new event (no ID yet) gets its ID here and is inserted. An event that already has an ID
    /// (EventService.EditAsync) updates the stored event.
    /// </summary>
    public async Task SaveAsync(Event eventToSave, CancellationToken ct)
    {
        if (eventToSave.Id == Guid.Empty)
        {
            eventToSave.AssignId(Guid.CreateVersion7());
            db.Events.Add(eventToSave.ToRecord());
        }
        else
        {
            EventRecord record = await WithChildren(db.Events)
                .SingleOrDefaultAsync(e => e.Id == eventToSave.Id, ct)
                ?? throw new ArgumentException("Event not found", nameof(eventToSave));
            record.CopyFrom(eventToSave);
        }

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

    public async Task<IReadOnlyList<Event>> GetActiveAsync(DateTime now, CancellationToken ct)
    {
        List<EventRecord> records = await WithChildren(db.Events.AsNoTracking())
            .Where(e => e.EndTime > now)
            .ToListAsync(ct);

        return records.Select(record => record.ToDomain()).ToList();
    }

    public async Task<Event?> GetEventAsync(Guid id)
    {
        EventRecord? record = await WithChildren(db.Events.AsNoTracking())
            .SingleOrDefaultAsync(e => e.Id == id);

        return record?.ToDomain();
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
