using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Simulated participants in every running event, with the events' real areas and zones from the
/// Api: the "sim" data mode. Needs only the Api, not ingestion, RabbitMQ or real phones.
/// <para>
/// Like the Api's broadcaster (ID-26), every tick sends one snapshot per running event, so Active
/// Event, the sidebar's circles and Home all have counts; upcoming and ended events get none. Each
/// event keeps its own crowd while it runs, also when the page changes.
/// </para>
/// <para>
/// Each zone with a capacity follows a profile chosen by its ID, so the same zone always behaves
/// the same: well below capacity, swinging around the 90 % warning, around full, or about 10 %
/// over. Its count moves gradually towards a target that swings slowly around the profile, so
/// zones cross 90 % and 100 % and the colours change while one watches. Zones without a capacity
/// get a crowd by their size. A few participants walk to a new spot in their zone every tick.
/// </para>
/// <para>
/// Like the Api's snapshot, each participant counts once, in the cell of their position, and in
/// every zone that position lies in (a stage and its front both count them), so the cells add up
/// to the participants in the event area. A zone created while the page is open gets its own
/// crowd from the next snapshot; a deleted zone's participants become walkers.
/// </para>
/// </summary>
public sealed class SimulatedHeatmapFeed : IHeatmapFeed
{
    // The Api's default cell size (about 22 × 22 m), with the grid's origin in the south-west
    // corner of the area's bounding box, like GridAggregator
    private const double CellSizeLat = 0.0002;
    private const double CellSizeLon = 0.00035;

    private readonly IEventsApi _events;
    private readonly TimeSpan _interval;
    private readonly Random _random;
    private readonly Dictionary<Guid, EventSimulation> _simulations = [];
    private Guid _followed;
    private CancellationTokenSource? _cancellationSource;
    private Task? _loop;

    /// <inheritdoc />
    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    // Made-up positions need no live connection; the events themselves come from the Api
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

    /// <summary>The page's event gets its snapshot first; every running event gets one.</summary>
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
                if (SnapshotReceived != null)
                {
                    foreach (HeatmapSnapshotDto snapshot in await NextSnapshotsAsync(cancellationToken))
                    {
                        Func<HeatmapSnapshotDto, Task>? handler = SnapshotReceived;
                        if (handler != null)
                        {
                            await handler(snapshot);
                        }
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
    /// The next snapshot of every event that is running now, as the Api has them now (so new and
    /// deleted zones are noticed); none when the Api cannot be reached.
    /// </summary>
    public async Task<IReadOnlyList<HeatmapSnapshotDto>> NextSnapshotsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<EventDto> events;
        try
        {
            events = await _events.GetEventsAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // The Api is down: send nothing this time and try again
            return [];
        }

        DateTime now = DateTime.UtcNow;
        List<EventDto> running = events
            .Where(e => e.StartTime <= now && now < e.EndTime)
            .OrderByDescending(e => e.EventId == _followed)
            .ToList();

        // An event that has ended or been deleted is forgotten
        foreach (Guid gone in _simulations.Keys.Except(running.Select(e => e.EventId)).ToList())
        {
            _simulations.Remove(gone);
        }

        return running.Select(NextSnapshot).ToList();
    }

    /// <summary>The next snapshot for <paramref name="e"/>; an event seen for the first time gets a crowd.</summary>
    public HeatmapSnapshotDto NextSnapshot(EventDto e)
    {
        if (!_simulations.TryGetValue(e.EventId, out EventSimulation? simulation))
        {
            simulation = new EventSimulation(_random);
            _simulations[e.EventId] = simulation;
        }

        HeatmapSnapshotDto snapshot = simulation.Next(e);
        simulation.Elapsed += _interval.TotalSeconds;
        return snapshot;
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

    /// <summary>
    /// How full a zone with a capacity is meant to be: Level, swinging Swing up and down. Chosen by
    /// the zone's ID, so there are zones of every kind: below 90 %, around 90 %, around 100 % and over.
    /// </summary>
    public static (double Level, double Swing) ProfileFor(Guid zoneId) => Profiles[(zoneId.GetHashCode() & 0x7FFFFFFF) % Profiles.Length];

    private static readonly (double Level, double Swing)[] Profiles =
    [
        (0.40, 0.06), (0.55, 0.06), (0.65, 0.05), (0.78, 0.05), (0.60, 0.08),
        (0.90, 0.04), (0.90, 0.04), (1.00, 0.05), (1.00, 0.05), (1.10, 0.05)
    ];

    /// <summary>The crowd of one running event.</summary>
    private sealed class EventSimulation(Random random)
    {
        // The share of participants that walk to a new spot every tick
        private const double MoveShare = 0.05;
        // How much of the way to its target a zone's count moves every tick
        private const double Approach = 0.3;

        private readonly List<Participant> _participants = [];
        private readonly List<Participant> _walkers = [];
        private readonly Dictionary<Guid, List<Participant>> _assigned = [];
        private List<ZoneState> _zones = [];
        private List<GeoPointDto> _area = [];

        /// <summary>Seconds simulated so far, for the zones' slow swing.</summary>
        public double Elapsed { get; set; }

        public HeatmapSnapshotDto Next(EventDto e)
        {
            bool first = _participants.Count == 0 && _zones.Count == 0;
            bool areaChanged = !SameArea(_area, e.Area);
            _area = e.Area;
            List<ZoneState> created = SyncZones(e.Zones, out bool zonesChanged);

            if (zonesChanged || areaChanged)
            {
                Recount();
            }
            if (first)
            {
                AddWalkers(Math.Max(20, (int)(CellsIn(_area) * 0.15)));
            }
            // Smallest first, so a stage's front is filled before the stage counts what is left
            int added = 0;
            foreach (ZoneState zone in created.OrderBy(zone => CellsIn(zone.Area)))
            {
                added += Populate(zone);
            }
            if (first)
            {
                // Spare walkers for the zones to draw from while their counts swing
                AddWalkers(Math.Max(10, added / 5));
            }

            // A new crowd settles at once (walkers placed by chance in a zone are counted there),
            // so the first snapshot already shows the profiles
            for (int round = 0; round < (first ? 12 : 0); round++)
            {
                Steer(Count());
            }

            Move();
            Steer(Count());
            return Snapshot(e, Count());
        }

        // Keeps the zone states in the event's order; returns the new ones
        private List<ZoneState> SyncZones(List<ZoneDto> zones, out bool changed)
        {
            Dictionary<Guid, ZoneState> old = _zones.ToDictionary(zone => zone.Id);
            List<ZoneState> created = [];
            changed = zones.Count != _zones.Count;
            List<ZoneState> next = [];

            foreach (ZoneDto dto in zones)
            {
                if (old.Remove(dto.ZoneId, out ZoneState? zone))
                {
                    if (!SameArea(zone.Area, dto.Area))
                    {
                        // Moved or reshaped: its crowd follows it
                        zone.SetArea(dto.Area);
                        changed = true;
                        foreach (Participant participant in _assigned[zone.Id])
                        {
                            Place(participant, zone.Area);
                        }
                    }
                    zone.Capacity = dto.Capacity;
                }
                else
                {
                    zone = new ZoneState(dto);
                    _assigned[zone.Id] = [];
                    created.Add(zone);
                    changed = true;
                }
                changed |= next.Count >= _zones.Count || _zones[next.Count].Id != zone.Id;
                next.Add(zone);
            }

            // A deleted zone's participants become walkers where they stand
            foreach (ZoneState deleted in old.Values)
            {
                foreach (Participant participant in _assigned[deleted.Id])
                {
                    participant.ZoneId = null;
                    _walkers.Add(participant);
                }
                _assigned.Remove(deleted.Id);
                changed = true;
            }

            _zones = next;
            return created;
        }

        private void AddWalkers(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Participant walker = new Participant();
                Place(walker, _area);
                _participants.Add(walker);
                _walkers.Add(walker);
            }
        }

        // A new zone's crowd: its target if it has a capacity, else a number by its size
        private int Populate(ZoneState zone)
        {
            int[] counts = Count();
            int index = _zones.IndexOf(zone);
            int count = zone.Capacity is int capacity
                ? Math.Max(0, (int)Math.Round(capacity * Target(zone)) - counts[index])
                : Math.Clamp((int)(Math.Max(1, CellsIn(zone.Area)) * (0.5 + 2.5 * random.NextDouble())), 5, 3000);

            for (int i = 0; i < count; i++)
            {
                Participant participant = new Participant { ZoneId = zone.Id };
                Place(participant, zone.Area);
                _participants.Add(participant);
                _assigned[zone.Id].Add(participant);
            }
            return count;
        }

        private void Move()
        {
            int moves = (int)(_participants.Count * MoveShare);
            for (int i = 0; i < moves; i++)
            {
                Participant participant = _participants[random.Next(_participants.Count)];
                Place(participant, participant.ZoneId is { } zoneId ? _zones.First(zone => zone.Id == zoneId).Area : _area);
            }
        }

        // Each zone with a capacity moves part of the way to its target: walkers step in, or
        // some of its own crowd walks off
        private void Steer(int[] counts)
        {
            for (int index = 0; index < _zones.Count; index++)
            {
                ZoneState zone = _zones[index];
                if (zone.Capacity is not int capacity)
                {
                    continue;
                }

                int difference = (int)Math.Round(capacity * Target(zone)) - counts[index];
                int steps = Math.Min(Math.Abs(difference), Math.Max(1, (int)Math.Ceiling(Math.Abs(difference) * Approach)));
                List<Participant> own = _assigned[zone.Id];
                for (int i = 0; i < steps; i++)
                {
                    if (difference > 0 && _walkers.Count > 0)
                    {
                        Participant walker = TakeRandom(_walkers);
                        walker.ZoneId = zone.Id;
                        own.Add(walker);
                        Place(walker, zone.Area);
                    }
                    else if (difference < 0 && own.Count > 0)
                    {
                        Participant leaving = TakeRandom(own);
                        leaving.ZoneId = null;
                        _walkers.Add(leaving);
                        Place(leaving, _area, avoid: zone);
                    }
                }
            }
        }

        // The zone's profile, swinging slowly (every zone at its own pace) with a little noise
        private double Target(ZoneState zone)
        {
            (double level, double swing) = ProfileFor(zone.Id);
            return Math.Max(0, level + swing * Math.Sin(2 * Math.PI * Elapsed / zone.Period + zone.Phase)
                               + 0.01 * (random.NextDouble() - 0.5));
        }

        private int[] Count()
        {
            int[] counts = new int[_zones.Count];
            foreach (Participant participant in _participants)
            {
                foreach (int index in participant.Zones)
                {
                    counts[index]++;
                }
            }
            return counts;
        }

        // The zones each participant stands in, after the zones or the area have changed
        private void Recount()
        {
            foreach (Participant participant in _participants)
            {
                participant.Zones = ZonesAt(participant.Latitude, participant.Longitude);
            }
        }

        private HeatmapSnapshotDto Snapshot(EventDto e, int[] counts)
        {
            double minLat = _area.Min(point => point.Latitude);
            double minLon = _area.Min(point => point.Longitude);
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
            for (int index = 0; index < _zones.Count; index++)
            {
                snapshot.Zones.Add(new ZoneCountDto
                {
                    Name = _zones[index].Name,
                    Capacity = _zones[index].Capacity,
                    Count = counts[index]
                });
            }

            return snapshot;
        }

        // A random spot in the polygon (and in the event's area), outside the zone to avoid if
        // one is given and it can be found
        private void Place(Participant participant, List<GeoPointDto> polygon, ZoneState? avoid = null)
        {
            (double latitude, double longitude) = RandomPointIn(polygon);
            for (int attempt = 0; attempt < 10 && avoid != null && avoid.Contains(latitude, longitude); attempt++)
            {
                (latitude, longitude) = RandomPointIn(polygon);
            }
            participant.Latitude = latitude;
            participant.Longitude = longitude;
            participant.Zones = ZonesAt(latitude, longitude);
        }

        private int[] ZonesAt(double latitude, double longitude)
        {
            List<int>? inside = null;
            for (int index = 0; index < _zones.Count; index++)
            {
                if (_zones[index].Contains(latitude, longitude))
                {
                    (inside ??= []).Add(index);
                }
            }
            return inside?.ToArray() ?? [];
        }

        // Tries random points in the polygon's bounding box; a very thin polygon may miss every
        // time, and then the participant stands at its corners' average
        private (double Latitude, double Longitude) RandomPointIn(List<GeoPointDto> polygon)
        {
            double south = polygon.Min(point => point.Latitude);
            double north = polygon.Max(point => point.Latitude);
            double west = polygon.Min(point => point.Longitude);
            double east = polygon.Max(point => point.Longitude);
            for (int attempt = 0; attempt < 50; attempt++)
            {
                double latitude = south + (north - south) * random.NextDouble();
                double longitude = west + (east - west) * random.NextDouble();
                if (Polygons.Contains(polygon, latitude, longitude) && Polygons.Contains(_area, latitude, longitude))
                {
                    return (latitude, longitude);
                }
            }
            return (polygon.Average(point => point.Latitude), polygon.Average(point => point.Longitude));
        }

        private Participant TakeRandom(List<Participant> list)
        {
            int index = random.Next(list.Count);
            Participant taken = list[index];
            list[index] = list[^1];
            list.RemoveAt(list.Count - 1);
            return taken;
        }

        private static bool SameArea(List<GeoPointDto> a, List<GeoPointDto> b) =>
            a.Count == b.Count && a.Zip(b).All(pair =>
                pair.First.Latitude == pair.Second.Latitude && pair.First.Longitude == pair.Second.Longitude);
    }

    // About how many grid cells the polygon's bounding box covers, to size a crowd
    private static int CellsIn(List<GeoPointDto> polygon)
    {
        double height = polygon.Max(point => point.Latitude) - polygon.Min(point => point.Latitude);
        double width = polygon.Max(point => point.Longitude) - polygon.Min(point => point.Longitude);
        return (int)(height / CellSizeLat * (width / CellSizeLon));
    }

    private sealed class ZoneState
    {
        public ZoneState(ZoneDto zone)
        {
            Id = zone.ZoneId;
            Name = zone.Name;
            Capacity = zone.Capacity;
            SetArea(zone.Area);
            // Every zone swings at its own pace, between 1.5 and 5 minutes
            int hash = zone.ZoneId.GetHashCode() & 0x7FFFFFFF;
            Period = 90 + hash % 210;
            Phase = hash % 628 / 100.0;
        }

        public Guid Id { get; }
        public string Name { get; }
        public int? Capacity { get; set; }
        public double Period { get; }
        public double Phase { get; }
        public List<GeoPointDto> Area { get; private set; } = [];
        private double _south, _north, _west, _east;

        public void SetArea(List<GeoPointDto> area)
        {
            Area = area;
            _south = area.Min(point => point.Latitude);
            _north = area.Max(point => point.Latitude);
            _west = area.Min(point => point.Longitude);
            _east = area.Max(point => point.Longitude);
        }

        // The bounding box first: most points are far from most zones
        public bool Contains(double latitude, double longitude) =>
            latitude >= _south && latitude <= _north && longitude >= _west && longitude <= _east
            && Polygons.Contains(Area, latitude, longitude);
    }

    private sealed class Participant
    {
        /// <summary>The zone the participant stays in, or null when walking between zones.</summary>
        public Guid? ZoneId { get; set; }
        /// <summary>The participant's latitude.</summary>
        public double Latitude { get; set; }
        /// <summary>The participant's longitude.</summary>
        public double Longitude { get; set; }
        /// <summary>The indices of the zones the participant's position lies in.</summary>
        public int[] Zones { get; set; } = [];
    }
}
