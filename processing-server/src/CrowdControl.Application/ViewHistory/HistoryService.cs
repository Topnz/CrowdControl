using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.ViewHistory;

/// <summary>
/// Reads an event's stored counts for the History page (ID-37): the moments in a range (the
/// dashboard asks for the chosen hour) and the highest counts in a range (the chosen day). Ranges
/// are half-open: <c>from</c> is included and <c>to</c> is not. Only the event's current zones are
/// included; a deleted zone's history is deleted with it (ID-36).
/// </summary>
public class HistoryService
{
    private readonly IEventRepository _events;
    private readonly IHistoryRepository _history;

    /// <summary>Creates the service for the events and the history in main-db.</summary>
    public HistoryService(IEventRepository events, IHistoryRepository history)
    {
        _events = events;
        _history = history;
    }

    /// <summary>
    /// The moments stored for the event in the range, oldest first, with each of its current zones'
    /// counts.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    /// <exception cref="ArgumentException"><paramref name="to"/> is not after <paramref name="from"/> (ParamName "to").</exception>
    public async Task<EventHistory> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct)
    {
        CheckRange(from, to);
        Event existing = await GetExistingAsync(eventId);

        IReadOnlyList<HistoryEntry> entries = await _history.GetEventEntriesAsync(eventId, from, to, ct);
        IReadOnlyList<ZoneHistoryEntry> zoneEntries =
            await _history.GetZoneEntriesAsync(existing.Zones.Select(zone => zone.Id).ToList(), from, to, ct);

        // Each moment gets its zones' counts in the event's zone order
        Dictionary<Guid, int> zoneOrder = existing.Zones
            .Select((zone, index) => (zone.Id, index))
            .ToDictionary(pair => pair.Id, pair => pair.index);
        ILookup<DateTime, ZoneHistoryEntry> zonesByMoment = zoneEntries.ToLookup(entry => entry.Timestamp);
        List<HistoryMoment> moments = entries
            .Select(entry => new HistoryMoment(
                entry.Timestamp,
                entry.ParticipantCount,
                zonesByMoment[entry.Timestamp].OrderBy(zone => zoneOrder[zone.ZoneId]).ToList()))
            .ToList();

        return new EventHistory(eventId, moments);
    }

    /// <summary>
    /// The highest count in the range for the event and each of its current zones, and the first moment
    /// it was reached.
    /// </summary>
    /// <exception cref="EventNotFoundException">No event has that ID.</exception>
    /// <exception cref="ArgumentException"><paramref name="to"/> is not after <paramref name="from"/> (ParamName "to").</exception>
    public async Task<HistoryPeaks> GetPeaksAsync(Guid eventId, DateTime from, DateTime to, CancellationToken ct)
    {
        CheckRange(from, to);
        Event existing = await GetExistingAsync(eventId);

        HistoryEntry? eventPeak = await _history.GetEventPeakAsync(eventId, from, to, ct);
        List<ZoneHistoryEntry> zonePeaks = new List<ZoneHistoryEntry>();
        foreach (Zone zone in existing.Zones)
        {
            ZoneHistoryEntry? peak = await _history.GetZonePeakAsync(zone.Id, from, to, ct);
            if (peak != null)
            {
                zonePeaks.Add(peak);
            }
        }

        return new HistoryPeaks(eventId, eventPeak, zonePeaks);
    }

    private static void CheckRange(DateTime from, DateTime to)
    {
        if (to <= from)
        {
            throw new ArgumentException("The end of the range must be after its start.", nameof(to));
        }
    }

    private async Task<Event> GetExistingAsync(Guid eventId)
    {
        Event? existing = await _events.GetEventAsync(eventId);
        return existing ?? throw new EventNotFoundException(eventId);
    }
}

/// <summary>An event's stored moments in a range, oldest first.</summary>
public sealed record EventHistory(Guid EventId, IReadOnlyList<HistoryMoment> Entries);

/// <summary>The counts at one stored moment: the event's and one per zone, in the event's zone order.</summary>
public sealed record HistoryMoment(DateTime Timestamp, int ParticipantCount, IReadOnlyList<ZoneHistoryEntry> Zones);

/// <summary>
/// The highest counts in a range, each with the first moment it was reached: the event's, or null
/// without entries, and one per zone that has entries in the range, in the event's zone order.
/// </summary>
public sealed record HistoryPeaks(Guid EventId, HistoryEntry? Event, IReadOnlyList<ZoneHistoryEntry> Zones);
