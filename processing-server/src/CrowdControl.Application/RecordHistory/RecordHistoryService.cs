using CrowdControl.Application.ManageEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Turns the window that has just ended into history entries and saves them. Called
/// periodically by a hosted service in the Api. The zones are read from the event repository
/// at the end of every window, so a zone created during an event is counted from the next
/// window, without ingestion-server knowing about it.
/// </summary>
public class RecordHistoryService
{
    private readonly ParticipantCounter _counter;
    private readonly IHistoryRepository _repository;
    private readonly IEventRepository _events;

    public RecordHistoryService(ParticipantCounter counter, IHistoryRepository repository, IEventRepository events)
    {
        _counter = counter;
        _repository = repository;
        _events = events;
    }

    /// <param name="timestamp">The end of the window in UTC (the server's clock, not the phones').</param>
    /// <returns>The number of event entries saved.</returns>
    public async Task<int> RecordAsync(DateTime timestamp, CancellationToken ct)
    {
        IReadOnlyList<EventWindow> windows = _counter.TakeWindow();
        if (windows.Count == 0)
        {
            return 0;
        }

        List<HistoryEntry> eventEntries = new List<HistoryEntry>();
        List<ZoneHistoryEntry> zoneEntries = new List<ZoneHistoryEntry>();
        foreach (EventWindow window in windows)
        {
            Event? storedEvent = await _events.GetEventAsync(window.EventId);
            if (storedEvent == null)
            {
                // Not an event in main-db (e.g. ingestion's demo event). Its entries would break
                // the foreign key and make the whole window fail, so the event is skipped.
                continue;
            }

            eventEntries.Add(new HistoryEntry(window.EventId, timestamp, window.ParticipantCount));
            // Every zone gets an entry, also with 0 participants, so playback (ID-38) can tell
            // "empty" from "no data"
            foreach (Zone zone in storedEvent.Zones)
            {
                zoneEntries.Add(new ZoneHistoryEntry(zone.Id, timestamp, window.CountInside(zone.Boundary)));
            }
        }

        if (eventEntries.Count == 0)
        {
            return 0;
        }

        await _repository.SaveAsync(eventEntries, zoneEntries, ct);
        return eventEntries.Count;
    }
}
