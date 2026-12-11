using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Sends a random snapshot every 3 seconds (like HeatmapBroadcaster in the Api), so the dashboard
/// can run without the Api. The crowd is at <see cref="FakeSmukfest"/>, the fake events' demo
/// event: each stage gets a count, which is spread over the stage's cells (most people in front),
/// and the rest walk around between the stages. The cells inside a zone add up to the zone's
/// count, so the map and the zone list agree. The zones cover the cases the UI must handle:
/// no capacity, close to 90 % of capacity, and over capacity.
/// <para>
/// Given the fake events, it follows the demo event as it is now, like the Api (ID-26): the
/// snapshot has the event's name and its zones, so a zone created with the fake gets a count in
/// the next snapshot (the people whose cell lies inside it), a deleted stage is left out, and
/// nothing is sent once the demo event is deleted.
/// </para>
/// </summary>
public class FakeHeatmapFeed : IHeatmapFeed
{
    // The grid starts in the festival area's south-west corner, like GridAggregator in the Api,
    // and uses the Api's default cell size (about 22 × 22 m)
    private const double MinLat = FakeSmukfest.South;
    private const double MinLon = FakeSmukfest.West;
    private const double CellSizeLat = 0.0002;
    private const double CellSizeLon = 0.00035;
    private static readonly int Rows = (int)Math.Ceiling((FakeSmukfest.North - FakeSmukfest.South) / CellSizeLat - 1e-9);
    private static readonly int Columns = (int)Math.Ceiling((FakeSmukfest.East - FakeSmukfest.West) / CellSizeLon - 1e-9);

    private readonly TimeSpan _interval;
    private readonly Random _random;
    private readonly IEventsApi? _events;
    private CancellationTokenSource? _cancellationSource;
    private Task? _loop;

    /// <inheritdoc />
    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    // Made-up data needs no connection
    /// <inheritdoc />
    public bool IsConnected => true;

    /// <summary>Creates the feed with a snapshot every 3 seconds around the made-up Smukfest.</summary>
    public FakeHeatmapFeed() : this(TimeSpan.FromSeconds(3), new Random())
    {
    }

    /// <summary>
    /// Creates the feed with a snapshot every 3 seconds for the fake events' demo event.
    /// </summary>
    /// <param name="events">The fake events, whose demo event the snapshots follow.</param>
    public FakeHeatmapFeed(IEventsApi events) : this(TimeSpan.FromSeconds(3), new Random(), events)
    {
    }

    // Tests pass a short interval and a seeded Random
    /// <summary>
    /// Creates the feed with the given interval and random numbers; tests pass a short interval and a
    /// seeded Random.
    /// </summary>
    public FakeHeatmapFeed(TimeSpan interval, Random random, IEventsApi? events = null)
    {
        _interval = interval;
        _random = random;
        _events = events;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        // Started already (the sidebar and Active Event both start it); one loop is enough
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
    /// The next snapshot of the demo event as the fake events have it now, or null when it has
    /// been deleted. Without the fake events, the demo event as it starts.
    /// </summary>
    public async Task<HeatmapSnapshotDto?> NextSnapshotAsync(CancellationToken cancellationToken = default)
    {
        if (_events == null)
        {
            return NextSnapshot();
        }

        try
        {
            return NextSnapshot(await _events.GetEventAsync(FakeEventsApi.DemoEventId, cancellationToken));
        }
        catch (EventNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// The next snapshot. With <paramref name="demoEvent"/>, its name and zones are used; without
    /// it, the five stages of <see cref="FakeSmukfest"/>.
    /// </summary>
    public HeatmapSnapshotDto NextSnapshot(EventDto? demoEvent = null)
    {
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            EventName = demoEvent?.Name ?? FakeSmukfest.Name,
            Timestamp = DateTime.UtcNow,
            MinLat = MinLat,
            MinLon = MinLon,
            CellSizeLat = CellSizeLat,
            CellSizeLon = CellSizeLon
        };

        int[,] counts = new int[Columns, Rows];

        // The crowd stays at the stages, also when a stage's zone has been deleted
        Dictionary<string, ZoneCountDto> stageCounts = new Dictionary<string, ZoneCountDto>(StringComparer.OrdinalIgnoreCase);
        foreach (FakeSmukfest.Stage stage in FakeSmukfest.Stages)
        {
            int count = _random.Next(stage.MinCount, stage.MaxCount + 1);
            List<(int Column, int Row)> cells = CellsWhere((latitude, longitude) => StageAt(latitude, longitude) == stage);
            // Most people stand in front of the stage (its southern edge), fewer at the back
            Spread(counts, cells, count, cell => 1.0 - 0.6 * RowFraction(cell.Row, cells));
            stageCounts[stage.Name] = new ZoneCountDto { Name = stage.Name, Capacity = stage.Capacity, Count = count };
        }

        // The rest walk between the stages: in about a third of the cells outside every zone
        List<(int Column, int Row)> paths = CellsWhere((latitude, longitude) => StageAt(latitude, longitude) is null)
            .Where(_ => _random.NextDouble() < 0.35)
            .ToList();
        Spread(counts, paths, _random.Next(FakeSmukfest.MinWalking, FakeSmukfest.MaxWalking + 1), _ => 1.0);

        // Only cells with positions are sent, like the Api
        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                if (counts[column, row] > 0)
                {
                    snapshot.Cells.Add(new CellDto { X = column, Y = row, Count = counts[column, row] });
                }
            }
        }

        if (demoEvent == null)
        {
            snapshot.Zones.AddRange(stageCounts.Values);
            return snapshot;
        }

        // The event's zones as they are now: a stage keeps its count and capacity, any other zone
        // counts the people in the cells whose centre lies inside it, with its own capacity (ID-27)
        foreach (ZoneDto zone in demoEvent.Zones)
        {
            snapshot.Zones.Add(stageCounts.TryGetValue(zone.Name, out ZoneCountDto? stageCount)
                ? stageCount
                : new ZoneCountDto { Name = zone.Name, Capacity = zone.Capacity, Count = CountInside(snapshot, zone.Area) });
        }

        return snapshot;
    }

    // The people in the snapshot's cells whose centre lies inside the area
    private static int CountInside(HeatmapSnapshotDto snapshot, List<GeoPointDto> area)
    {
        return snapshot.Cells
            .Where(cell => Contains(area,
                snapshot.MinLat + (cell.Y + 0.5) * snapshot.CellSizeLat,
                snapshot.MinLon + (cell.X + 0.5) * snapshot.CellSizeLon))
            .Sum(cell => cell.Count);
    }

    private static bool Contains(List<GeoPointDto> area, double latitude, double longitude) =>
        Polygons.Contains(area, latitude, longitude);

    // The cells whose centre satisfies the condition
    private static List<(int Column, int Row)> CellsWhere(Func<double, double, bool> condition)
    {
        List<(int Column, int Row)> cells = [];
        for (int column = 0; column < Columns; column++)
        {
            for (int row = 0; row < Rows; row++)
            {
                double latitude = MinLat + (row + 0.5) * CellSizeLat;
                double longitude = MinLon + (column + 0.5) * CellSizeLon;
                if (condition(latitude, longitude))
                {
                    cells.Add((column, row));
                }
            }
        }
        return cells;
    }

    // 0 for the stage's southern row (in front of the stage), 1 for its northern row
    private static double RowFraction(int row, List<(int Column, int Row)> cells)
    {
        int first = cells.Min(cell => cell.Row);
        int last = cells.Max(cell => cell.Row);
        return last == first ? 0 : (double)(row - first) / (last - first);
    }

    private static FakeSmukfest.Stage? StageAt(double latitude, double longitude)
    {
        return FakeSmukfest.Stages.FirstOrDefault(stage => stage.Contains(latitude, longitude));
    }

    // Spreads exactly "total" people over the cells, in proportion to a random weight times the
    // cell's weight, so the cells add up to the total
    private void Spread(int[,] counts, List<(int Column, int Row)> cells, int total, Func<(int Column, int Row), double> weight)
    {
        if (cells.Count == 0)
        {
            return;
        }

        double[] weights = cells.Select(cell => (0.4 + 0.6 * _random.NextDouble()) * weight(cell)).ToArray();
        double sum = weights.Sum();
        int given = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            int share = (int)(total * weights[i] / sum);
            counts[cells[i].Column, cells[i].Row] += share;
            given += share;
        }

        // What rounding down left over goes to the busiest cell
        int busiest = Array.IndexOf(weights, weights.Max());
        counts[cells[busiest].Column, cells[busiest].Row] += total - given;
    }

    /// <summary>Stops the feed; <see cref="StartAsync"/> starts it again (ID-32).</summary>
    public async Task StopAsync()
    {
        // Clear the fields before awaiting, so a StartAsync that runs while this method waits
        // (the next page starting the feed) is not overwritten.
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
}
