using CrowdControl.Domain;

namespace CrowdControl.Application.RecordHistory;

/// <summary>
/// Turns the participant counts of the window that has just ended into history entries and
/// saves them. Called periodically by a hosted service in the Api.
/// </summary>
public class RecordHistoryService
{
    private readonly ParticipantCounter _counter;
    private readonly IHistoryRepository _repository;

    public RecordHistoryService(ParticipantCounter counter, IHistoryRepository repository)
    {
        _counter = counter;
        _repository = repository;
    }

    /// <param name="timestamp">The end of the window in UTC (the server's clock, not the phones').</param>
    /// <returns>The number of event entries saved.</returns>
    public async Task<int> RecordAsync(DateTime timestamp, CancellationToken ct)
    {
        IReadOnlyList<EventParticipantCount> counts = _counter.TakeCounts();
        if (counts.Count == 0)
        {
            return 0;
        }

        List<HistoryEntry> eventEntries = new List<HistoryEntry>();
        List<ZoneHistoryEntry> zoneEntries = new List<ZoneHistoryEntry>();
        foreach (EventParticipantCount count in counts)
        {
            eventEntries.Add(new HistoryEntry(count.EventId, timestamp, count.ParticipantCount));
            foreach (ZoneParticipantCount zone in count.Zones)
            {
                zoneEntries.Add(new ZoneHistoryEntry(zone.ZoneId, timestamp, zone.ParticipantCount));
            }
        }

        await _repository.SaveAsync(eventEntries, zoneEntries, ct);
        return eventEntries.Count;
    }
}
