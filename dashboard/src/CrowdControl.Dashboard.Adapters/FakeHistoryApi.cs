using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IHistoryApi"/> without the Api (?feed=fake): made-up history for any event the fake
/// <see cref="IEventsApi"/> knows, one entry every 5 minutes (like the Api's history job) from the
/// event's start until its end or now. The counts follow the time of day (few in the morning, most
/// in the evening), so a festival's stages go over capacity in the evening; zones named like
/// <see cref="FakeSmukfest"/>'s stages use their capacities and sizes. The same event and moment
/// always give the same numbers, so a reload shows the same history.
/// </summary>
public class FakeHistoryApi : IHistoryApi
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    // How busy the festival is in each hour of the day (local time), as a share of the busiest
    private static readonly double[] Activity =
    [
        0.85, 0.70, 0.45, 0.20, 0.10, 0.05, 0.05, 0.05, 0.08, 0.12, 0.20, 0.30,
        0.40, 0.48, 0.55, 0.60, 0.65, 0.72, 0.80, 0.88, 0.95, 1.00, 1.00, 0.95
    ];

    // An event or zone that is not one of the fake Smukfest's
    private const int OtherZoneSize = 300;
    private const int OtherEventSize = 600;

    private readonly IEventsApi _events;

    public FakeHistoryApi(IEventsApi events)
    {
        _events = events;
    }

    public async Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        EventDto e = await _events.GetEventAsync(eventId, cancellationToken);

        DateTime last = e.EndTime < DateTime.UtcNow ? e.EndTime : DateTime.UtcNow;
        List<HistoryEntryDto> entries = [];
        for (DateTime timestamp = e.StartTime; timestamp <= last; timestamp += Interval)
        {
            if (timestamp >= from && timestamp <= to)
            {
                entries.Add(Entry(e, timestamp));
            }
        }

        return new EventHistoryDto { EventId = eventId, Entries = entries };
    }

    private static HistoryEntryDto Entry(EventDto e, DateTime timestamp)
    {
        Random random = new Random(HashCode.Combine(e.EventId, timestamp.Ticks));
        double activity = Activity[timestamp.ToLocalTime().Hour];

        List<ZoneHistoryEntryDto> zones = e.Zones.Select(zone =>
        {
            FakeSmukfest.Stage? stage = FakeSmukfest.Stages.FirstOrDefault(
                candidate => string.Equals(candidate.Name, zone.Name, StringComparison.OrdinalIgnoreCase));
            int size = stage?.MaxCount ?? OtherZoneSize;
            return new ZoneHistoryEntryDto
            {
                ZoneId = zone.ZoneId,
                Name = zone.Name,
                Capacity = stage?.Capacity,
                ParticipantCount = Count(size, activity, random)
            };
        }).ToList();

        int walking = e.Zones.Count == 0
            ? Count(OtherEventSize, activity, random)
            : Count(FakeSmukfest.MaxWalking, activity, random);

        return new HistoryEntryDto
        {
            Timestamp = timestamp,
            ParticipantCount = zones.Sum(zone => zone.ParticipantCount) + walking,
            Zones = zones
        };
    }

    // The size scaled by how busy it is, with ±12 % noise
    private static int Count(int size, double activity, Random random)
    {
        return (int)Math.Round(size * activity * (0.88 + 0.24 * random.NextDouble()));
    }
}
