using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.ManageEvent;

// Rule: ID is only valid after the event is saved.
// Every change is published to ingestion-server after it is saved (ID-23), and given to the live
// overview, so a new zone is counted at once (ID-26).
public class EventService(IEventRepository eventRepository, IEventChangePublisher eventChangePublisher,
    ILiveEventMonitor liveMonitor)
{
    public async Task<Event> CreateAsync(string name, DateTime startTime, DateTime endTime, int sendInterval, IEnumerable<GeoPoint> geoPoints, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // An event that has already ended can never receive positions, so it is most likely a
        // typo. An event that has started but not ended is allowed (created while it is running).
        // The rule needs the current time, which the domain does not know, so it lives here.
        if (endTime <= DateTime.UtcNow)
        {
            throw new ArgumentException("End time must be in the future", nameof(endTime));
        }

        Boundary boundary = new Boundary(geoPoints);
        Event newEvent = new Event(name, startTime, endTime, sendInterval, boundary);
        await eventRepository.SaveAsync(newEvent, ct);
        await eventChangePublisher.PublishCreatedAsync(newEvent, ct);
        liveMonitor.EventChanged(newEvent);

        return newEvent;
    }

    public async Task<Event> EditAsync(Guid id, string name, DateTime startTime, DateTime endTime, int sendInterval, IEnumerable<GeoPoint> geoPoints, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        // An event that has already ended can never receive positions, so it is most likely a
        // typo. An event that has started but not ended is allowed (created while it is running).
        // The rule needs the current time, which the domain does not know, so it lives here.
        if (endTime <= DateTime.UtcNow)
        {
            throw new ArgumentException("End time must be in the future", nameof(endTime));
        }

        Event existingEvent = await GetExistingAsync(id);

        // The existing event is changed instead of replaced by a new one, so it keeps its zones.
        // SaveAsync is only for new events (it assigns the ID), so a change goes through UpdateAsync.
        Boundary boundary = new Boundary(geoPoints);
        existingEvent.Update(name, startTime, endTime, sendInterval, boundary);
        await eventRepository.UpdateAsync(existingEvent, ct);
        await eventChangePublisher.PublishUpdatedAsync(existingEvent, ct);
        liveMonitor.EventChanged(existingEvent);

        return existingEvent;
    }
    
    /// <summary>One event with its zones (GET /events/{eventId}).</summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    public Task<Event> GetEventAsync(Guid eventId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return GetExistingAsync(eventId);
    }

    /// <summary>
    /// Creates a zone in an existing event (ID-25, POST /events/{eventId}/zones). The zone gets
    /// its ID here (decision 5); the event checks that it lies inside the event's area and that
    /// the name is unique, and throws ArgumentException otherwise. capacity is optional (ID-27,
    /// at least 1; the domain throws ArgumentOutOfRangeException otherwise). The zone is saved as part of
    /// the event, so it is also in GET /events/active from now on.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    public async Task<Zone> AddZoneAsync(Guid eventId, string name, IEnumerable<GeoPoint> geoPoints, int? capacity, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        Event existingEvent = await GetExistingAsync(eventId);

        Zone zone = new Zone(Guid.CreateVersion7(), name, new Boundary(geoPoints), capacity);
        existingEvent.AddZone(zone);
        await eventRepository.UpdateAsync(existingEvent, ct);

        // A new zone is sent as EventUpdated with the whole zone list (contract)
        await eventChangePublisher.PublishUpdatedAsync(existingEvent, ct);
        liveMonitor.EventChanged(existingEvent);

        return zone;
    }

    /// <summary>
    /// Edits a zone's name, area and capacity (ID-34, PUT /events/{eventId}/zones/{zoneId}); the
    /// ID and history are kept. Invalid values throw ArgumentException, as in AddZoneAsync.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    /// <exception cref="ZoneNotFoundException">The event has no zone with that ID.</exception>
    public async Task<Zone> EditZoneAsync(Guid eventId, Guid zoneId, string name, IEnumerable<GeoPoint> geoPoints, int? capacity, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        Event existingEvent = await GetExistingAsync(eventId);

        // 404 before the values are checked, as for a missing event
        if (existingEvent.Zones.All(existing => existing.Id != zoneId))
        {
            throw new ZoneNotFoundException(eventId, zoneId);
        }

        Zone zone = new Zone(zoneId, name, new Boundary(geoPoints), capacity);
        existingEvent.EditZone(zone);
        await eventRepository.UpdateAsync(existingEvent, ct);

        await eventChangePublisher.PublishUpdatedAsync(existingEvent, ct);
        liveMonitor.EventChanged(existingEvent);

        return zone;
    }

    /// <summary>
    /// Deletes a zone from an event (ID-36, DELETE /events/{eventId}/zones/{zoneId}), also in an
    /// ended event. The zone's history goes with it (ON DELETE CASCADE in main-db); the event and
    /// its own history are kept. Afterwards EventUpdated is published with the remaining zones,
    /// as when a zone is created.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    /// <exception cref="ZoneNotFoundException">The event has no zone with that ID.</exception>
    public async Task DeleteZoneAsync(Guid eventId, Guid zoneId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        Event existingEvent = await GetExistingAsync(eventId);

        if (!existingEvent.RemoveZone(zoneId))
        {
            throw new ZoneNotFoundException(eventId, zoneId);
        }

        await eventRepository.UpdateAsync(existingEvent, ct);
        await eventChangePublisher.PublishUpdatedAsync(existingEvent, ct);
        liveMonitor.EventChanged(existingEvent);
    }

    /// <summary>
    /// Deletes an event with its area, zones and history (ID-35, DELETE /events/{eventId}).
    /// Upcoming, running and ended events can all be deleted (decided 2026-12-03). Afterwards
    /// EventDeleted is published, so ingestion-server stops accepting positions for the event.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    public async Task DeleteAsync(Guid eventId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        bool deleted = await eventRepository.DeleteAsync(eventId, ct);
        if (!deleted)
        {
            throw new EventNotFoundException(eventId);
        }

        await eventChangePublisher.PublishDeletedAsync(eventId, ct);
        liveMonitor.EventDeleted(eventId);
    }

    private async Task<Event> GetExistingAsync(Guid eventId)
    {
        Event? existingEvent = await eventRepository.GetEventAsync(eventId);
        return existingEvent ?? throw new EventNotFoundException(eventId);
    }

    public Task<IReadOnlyList<Event>> GetActiveAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return eventRepository.GetActiveAsync(DateTime.UtcNow, ct);
    }

    /// <summary>
    /// Every event with its zones, also ended ones (GET /events). The dashboard splits them into
    /// Active Events and Past Events itself (ID-24, ID-37), so no time is needed here.
    /// </summary>
    public Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return eventRepository.GetAllAsync(ct);
    }
}