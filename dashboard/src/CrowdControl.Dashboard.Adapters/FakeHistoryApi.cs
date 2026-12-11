using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IHistoryApi"/> without the Api (?feed=fake): made-up history for any event the fake
/// <see cref="IEventsApi"/> knows, one moment per send interval from the event's start until its
/// end or now, like the Api stores it (ID-37). The counts follow the time of day (few in the
/// morning, most in the evening), so a festival's stages go over capacity in the evening; zones
/// named like <see cref="FakeSmukfest"/>'s stages use their sizes. The same event and moment always
/// give the same numbers, so a reload shows the same history.
/// </summary>
public class FakeHistoryApi : IHistoryApi
{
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

    /// <summary>Creates the fake, which makes up counts for the fake events.</summary>
    public FakeHistoryApi(IEventsApi events)
    {
        _events = events;
    }

    /// <inheritdoc />
    public async Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        EventDto e = await _events.GetEventAsync(eventId, cancellationToken);
        return new EventHistoryDto { EventId = eventId, Entries = Moments(e, from, to).Select(moment => Entry(e, moment)).ToList() };
    }

    /// <inheritdoc />
    public async Task<HistoryPeaksDto> GetPeaksAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        EventDto e = await _events.GetEventAsync(eventId, cancellationToken);

        // The first entry with the highest count, as the Api does
        PeakDto? eventPeak = null;
        Dictionary<Guid, ZonePeakDto> zonePeaks = [];
        foreach (DateTime moment in Moments(e, from, to))
        {
            HistoryEntryDto entry = Entry(e, moment);
            if (eventPeak is null || entry.ParticipantCount > eventPeak.ParticipantCount)
            {
                eventPeak = new PeakDto { ParticipantCount = entry.ParticipantCount, Timestamp = moment };
            }
            foreach (HistoryZoneCountDto zone in entry.Zones)
            {
                if (!zonePeaks.TryGetValue(zone.ZoneId, out ZonePeakDto? peak) || zone.ParticipantCount > peak.ParticipantCount)
                {
                    zonePeaks[zone.ZoneId] = new ZonePeakDto { ZoneId = zone.ZoneId, ParticipantCount = zone.ParticipantCount, Timestamp = moment };
                }
            }
        }

        return new HistoryPeaksDto
        {
            EventId = eventId,
            Event = eventPeak,
            Zones = e.Zones.Where(zone => zonePeaks.ContainsKey(zone.ZoneId)).Select(zone => zonePeaks[zone.ZoneId]).ToList()
        };
    }

    // The event's start plus a whole number of send intervals, inside [from, to), while the event ran
    private static IEnumerable<DateTime> Moments(EventDto e, DateTime from, DateTime to)
    {
        TimeSpan interval = TimeSpan.FromSeconds(e.SendIntervalSeconds);
        DateTime now = DateTime.UtcNow;
        DateTime first = e.StartTime;
        if (from > first)
        {
            // The first moment at or after from
            long steps = ((from - e.StartTime).Ticks + interval.Ticks - 1) / interval.Ticks;
            first = e.StartTime.AddTicks(steps * interval.Ticks);
        }
        for (DateTime moment = first; moment < to && moment < e.EndTime && moment <= now; moment += interval)
        {
            yield return moment;
        }
    }

    private static HistoryEntryDto Entry(EventDto e, DateTime timestamp)
    {
        Random random = new Random(HashCode.Combine(e.EventId, timestamp.Ticks));
        double activity = Activity[timestamp.ToLocalTime().Hour];

        List<HistoryZoneCountDto> zones = e.Zones.Select(zone =>
        {
            FakeSmukfest.Stage? stage = FakeSmukfest.Stages.FirstOrDefault(
                candidate => string.Equals(candidate.Name, zone.Name, StringComparison.OrdinalIgnoreCase));
            return new HistoryZoneCountDto
            {
                ZoneId = zone.ZoneId,
                ParticipantCount = Count(stage?.MaxCount ?? OtherZoneSize, activity, random)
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
