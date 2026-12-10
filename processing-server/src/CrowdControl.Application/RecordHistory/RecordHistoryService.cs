using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Stores the live counts of every running event once per send interval (ID-37), at the event's
/// start time plus a whole number of intervals (<see cref="HistorySlots"/>). The counts are those of
/// <see cref="LiveEventMonitor"/>, the same as the live overview (ID-26): each participant's latest
/// position within the window, so history shows what the organizer saw then, and a running event
/// without participants is stored as 0. Called every second by a hosted service in the Api; a tick
/// stores only the events whose next moment has come.
/// </summary>
public class RecordHistoryService
{
    private readonly LiveEventMonitor _monitor;
    private readonly HistorySlots _slots;
    private readonly IHistoryRepository _repository;

    /// <summary>
    /// Creates the service for the live counts, the rule for the moments and the history in main-db.
    /// </summary>
    public RecordHistoryService(LiveEventMonitor monitor, HistorySlots slots, IHistoryRepository repository)
    {
        _monitor = monitor;
        _slots = slots;
        _repository = repository;
    }

    /// <summary>
    /// Stores the counts of every running event whose next moment has come and has not been stored yet.
    /// </summary>
    /// <param name="nowUtc">The server's clock (not the phones').</param>
    /// <returns>The number of event entries saved.</returns>
    public async Task<int> RecordAsync(DateTime nowUtc, CancellationToken ct)
    {
        List<HistoryEntry> eventEntries = new List<HistoryEntry>();
        List<ZoneHistoryEntry> zoneEntries = new List<ZoneHistoryEntry>();
        List<(Guid EventId, DateTime Slot)> stored = new List<(Guid, DateTime)>();
        _slots.NoteTick(nowUtc);

        foreach (LiveCounts counts in _monitor.CountRunningEvents(nowUtc))
        {
            Event running = counts.Event;
            if (_slots.IsWarmingUp(running, nowUtc))
            {
                continue;
            }

            DateTime slot = HistorySlots.SlotAt(running, nowUtc);
            DateTime? last = _slots.LastStored(running.Id);
            // "<=": the send interval may have been edited, so the new step can land on or before
            // the last moment; the next one after it is stored
            if (last >= slot)
            {
                continue;
            }
            // First time since the Api started: the moment may have been stored before a restart
            if (last == null && await _repository.ExistsAsync(running.Id, slot, ct))
            {
                _slots.MarkStored(running.Id, slot);
                continue;
            }

            eventEntries.Add(new HistoryEntry(running.Id, slot, counts.ParticipantCount));
            // Every zone gets an entry, also with 0 participants, so the History page can tell
            // "empty" from "no data"
            zoneEntries.AddRange(counts.Zones.Select(zone => new ZoneHistoryEntry(zone.ZoneId, slot, zone.ParticipantCount)));
            stored.Add((running.Id, slot));
        }

        if (eventEntries.Count == 0)
        {
            return 0;
        }

        await _repository.SaveAsync(eventEntries, zoneEntries, ct);
        foreach ((Guid eventId, DateTime slot) in stored)
        {
            _slots.MarkStored(eventId, slot);
        }
        return eventEntries.Count;
    }
}
