using CrowdControl.Domain;

namespace CrowdControl.Application.ManageEvent;

// Rule: ID is only valid after the event is saved
public class EventService(IEventRepository eventRepository)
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

        if (await GetEventAsync(id, ct) == null)
        {
            throw new ArgumentException("Event does not exist");
        }

        // The existing event is changed instead of replaced by a new one, so it keeps its zones.
        // SaveAsync is only for new events (it assigns the ID), so a change goes through UpdateAsync.
        Boundary boundary = new Boundary(geoPoints);
        Event newEvent = new Event(name, startTime, endTime, sendInterval, boundary);
        newEvent.AssignId(id);
        await eventRepository.SaveAsync(newEvent, ct);
        
        return newEvent;
    }

    public async Task<Event> GetEventAsync(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (await eventRepository.GetEventAsync(id) == null)
        {
            return null;
        }
        else
        {
            return await eventRepository.GetEventAsync(id);   
        }
    }
    
    public Task<IReadOnlyList<Event>> GetActiveAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return eventRepository.GetActiveAsync(DateTime.UtcNow, ct);
    }
}