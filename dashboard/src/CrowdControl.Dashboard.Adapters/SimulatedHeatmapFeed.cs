using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Simulated positions for the event the page shows (<see cref="IHeatmapFeed.Follow"/>), with
/// the event's real area and zones from the Api: the "sim" data mode. Needs only the Api, not
/// ingestion, RabbitMQ or real phones.
/// <para>
/// A fixed crowd of simulated participants stands in the event's area, most of them in its zones
/// (more in a larger zone). Every snapshot, some of them move to a new spot in the same zone, so
/// the counts change a little but stay plausible. Like the Api's snapshot (ID-26), each participant
/// counts once, in the cell of their position, and in every zone that position lies in, so the
/// cells add up to the participants in the event area. A zone created while the page is open gets
/// its own crowd from the next snapshot; a deleted zone's participants become walkers.
/// </para>
/// </summary>
public sealed class SimulatedHeatmapFeed : IHeatmapFeed
{
    // The Api's default cell size (about 22 × 22 m), with the grid's origin in the south-west
    // corner of the area's bounding box, like GridAggregator
    private const double CellSizeLat = 0.0002;
    private const double CellSizeLon = 0.00035;
    // The share of participants that move to a new spot between two snapshots
    private const double MoveShare = 0.15;

    private readonly IEventsApi _events;
    private readonly TimeSpan _interval;
    private readonly Random _random;
    private readonly List<Participant> _participants = [];
    private readonly HashSet<Guid> _populatedZones = [];
    private Guid _followed;
    private Guid _simulated;
    private CancellationTokenSource? _cancellationSource;
    private Task? _loop;

    /// <inheritdoc />
    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    // Made-up positions need no live connection; the event itself comes from the Api
    /// <inheritdoc />
    public bool IsConnected => true;

    /// <summary>Creates the feed with a snapshot every 3 seconds.</summary>
    public SimulatedHeatmapFeed(IEventsApi events) : this(events, TimeSpan.FromSeconds(3), new Random())
    {
    }

    // Tests pass a short interval and a seeded Random
    /// <summary>
    /// Creates the feed with the given interval and random numbers; tests pass a short interval and a
    /// seeded Random.
    /// </summary>
    public SimulatedHeatmapFeed(IEventsApi events, TimeSpan interval, Random random)
    {
        _events = events;
        _interval = interval;
        _random = random;
    }

    /// <summary>
    /// Makes the snapshots follow the event shown on the page, inside its real area and zones.
    /// </summary>
    public void Follow(Guid eventId)
    {
        _followed = eventId;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_loop is not null)
        {
            return Task.CompletedTask;
        }
        _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _loop = RunAsync(_cancellationSource.Token);
        return Task.CompletedTask;
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(_interval);
        try
        {
            do
            {
                Func<HeatmapSnapshotDto, Task>? handler = SnapshotReceived;
                if (handler != null)
                {
                    HeatmapSnapshotDto? snapshot = await NextSnapshotAsync(cancellationToken);
                    if (snapshot != null)
                    {
                        await handler(snapshot);
                    }
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Stopped by StopAsync
        }
    }

    /// <summary>
    /// The next snapshot of the followed event as the Api has it now (so new and deleted zones are
    /// noticed), or null when no event is followed, it is gone, or the Api cannot be reached.
    /// </summary>
    public async Task<HeatmapSnapshotDto?> NextSnapshotAsync(CancellationToken cancellationToken = default)
    {
        Guid eventId = _followed;
        if (eventId == Guid.Empty)
        {
            return null;
        }

        EventDto e;
        try
        {
            e = await _events.GetEventAsync(eventId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Not found (deleted) or the Api is down: send nothing this time and try again
            return null;
        }

        // The page may have moved on to another event while the Api answered
        return eventId == _followed ? NextSnapshot(e) : null;
    }

    /// <summary>The next snapshot for <paramref name="e"/>; a new event gets a new crowd.</summary>
    public HeatmapSnapshotDto NextSnapshot(EventDto e)
    {
        if (e.EventId != _simulated)
        {
            _participants.Clear();
            _populatedZones.Clear();
            _simulated = e.EventId;
        }

        Dictionary<Guid, ZoneDto> zones = e.Zones.ToDictionary(zone => zone.ZoneId);

        // Move some of the crowd before adding any, so a new crowd starts where it was placed
        foreach (Participant participant in _participants)
        {
            if (_random.NextDouble() < MoveShare)
            {
                Place(participant, e, zones);
            }
        }

        // A crowd for the event's walkers the first time, and for every zone not populated yet
        if (_participants.Count == 0)
        {
            AddCrowd(e, null, Math.Max(20, (int)(CellsIn(e.Area) * 0.15)), zones);
        }
        foreach (ZoneDto zone in e.Zones.Where(zone => _populatedZones.Add(zone.ZoneId)))
        {
            int cells = Math.Max(1, CellsIn(zone.Area));
            AddCrowd(e, zone.ZoneId, Math.Clamp((int)(cells * (0.5 + 2.5 * _random.NextDouble())), 5, 3000), zones);
        }

        double minLat = e.Area.Min(point => point.Latitude);
        double minLon = e.Area.Min(point => point.Longitude);
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            EventName = e.Name,
            Timestamp = DateTime.UtcNow,
            MinLat = minLat,
            MinLon = minLon,
            CellSizeLat = CellSizeLat,
            CellSizeLon = CellSizeLon
        };

        Dictionary<(int X, int Y), int> cellCounts = [];
        foreach (Participant participant in _participants)
        {
            (int X, int Y) cell = ((int)Math.Floor((participant.Longitude - minLon) / CellSizeLon),
                (int)Math.Floor((participant.Latitude - minLat) / CellSizeLat));
            cellCounts[cell] = cellCounts.GetValueOrDefault(cell) + 1;
        }
        snapshot.Cells.AddRange(cellCounts
            .OrderBy(pair => pair.Key.X).ThenBy(pair => pair.Key.Y)
            .Select(pair => new CellDto { X = pair.Key.X, Y = pair.Key.Y, Count = pair.Value }));

        // The zone's own capacity from the Api (ID-27)
        foreach (ZoneDto zone in e.Zones)
        {
            snapshot.Zones.Add(new ZoneCountDto
            {
                Name = zone.Name,
                Capacity = zone.Capacity,
                Count = _participants.Count(participant => Polygons.Contains(zone.Area, participant.Latitude, participant.Longitude))
            });
        }

        return snapshot;
    }

    private void AddCrowd(EventDto e, Guid? zoneId, int count, Dictionary<Guid, ZoneDto> zones)
    {
        for (int i = 0; i < count; i++)
        {
            Participant participant = new Participant { ZoneId = zoneId };
            Place(participant, e, zones);
            _participants.Add(participant);
        }
    }

    // A random spot in the participant's zone, or anywhere in the event's area for a walker (also
    // when their zone has been deleted)
    private void Place(Participant participant, EventDto e, Dictionary<Guid, ZoneDto> zones)
    {
        List<GeoPointDto> area = participant.ZoneId is { } zoneId && zones.TryGetValue(zoneId, out ZoneDto? zone)
            ? zone.Area
            : e.Area;
        (participant.Latitude, participant.Longitude) = RandomPointIn(area, e.Area);
    }

    // Tries random points in the polygon's bounding box; a very thin polygon may miss every time,
    // and then the participant stands at its corners' average
    private (double Latitude, double Longitude) RandomPointIn(List<GeoPointDto> polygon, List<GeoPointDto> eventArea)
    {
        double south = polygon.Min(point => point.Latitude);
        double north = polygon.Max(point => point.Latitude);
        double west = polygon.Min(point => point.Longitude);
        double east = polygon.Max(point => point.Longitude);
        for (int attempt = 0; attempt < 50; attempt++)
        {
            double latitude = south + (north - south) * _random.NextDouble();
            double longitude = west + (east - west) * _random.NextDouble();
            if (Polygons.Contains(polygon, latitude, longitude) && Polygons.Contains(eventArea, latitude, longitude))
            {
                return (latitude, longitude);
            }
        }
        return (polygon.Average(point => point.Latitude), polygon.Average(point => point.Longitude));
    }

    // About how many grid cells the polygon's bounding box covers, to size a crowd
    private static int CellsIn(List<GeoPointDto> polygon)
    {
        double height = polygon.Max(point => point.Latitude) - polygon.Min(point => point.Latitude);
        double width = polygon.Max(point => point.Longitude) - polygon.Min(point => point.Longitude);
        return (int)(height / CellSizeLat * (width / CellSizeLon));
    }

    /// <summary>Stops the feed; <see cref="StartAsync"/> starts it again (ID-32).</summary>
    public async Task StopAsync()
    {
        CancellationTokenSource? cancellationSource = _cancellationSource;
        Task? loop = _loop;
        _cancellationSource = null;
        _loop = null;

        if (cancellationSource != null)
        {
            await cancellationSource.CancelAsync();
            if (loop != null)
            {
                await loop;
            }
            cancellationSource.Dispose();
        }
    }

    /// <summary>Stops the feed.</summary>
    public async ValueTask DisposeAsync() => await StopAsync();

    private sealed class Participant
    {
        /// <summary>The zone the participant stays in, or null when walking between zones.</summary>
        public Guid? ZoneId { get; init; }
        /// <summary>The participant's latitude.</summary>
        public double Latitude { get; set; }
        /// <summary>The participant's longitude.</summary>
        public double Longitude { get; set; }
    }
}
