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
    private CancellationTokenSource? _cancellationSource;
    private Task? _loop;

    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    public FakeHeatmapFeed() : this(TimeSpan.FromSeconds(3), new Random())
    {
    }

    // Tests pass a short interval and a seeded Random
    public FakeHeatmapFeed(TimeSpan interval, Random random)
    {
        _interval = interval;
        _random = random;
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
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
                    await handler(NextSnapshot());
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Stopped by DisposeAsync
        }
    }

    public HeatmapSnapshotDto NextSnapshot()
    {
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            EventName = FakeSmukfest.Name,
            Timestamp = DateTime.UtcNow,
            MinLat = MinLat,
            MinLon = MinLon,
            CellSizeLat = CellSizeLat,
            CellSizeLon = CellSizeLon
        };

        int[,] counts = new int[Columns, Rows];

        foreach (FakeSmukfest.Stage stage in FakeSmukfest.Stages)
        {
            int count = _random.Next(stage.MinCount, stage.MaxCount + 1);
            List<(int Column, int Row)> cells = CellsWhere((latitude, longitude) => StageAt(latitude, longitude) == stage);
            // Most people stand in front of the stage (its southern edge), fewer at the back
            Spread(counts, cells, count, cell => 1.0 - 0.6 * RowFraction(cell.Row, cells));
            snapshot.Zones.Add(new ZoneCountDto { Name = stage.Name, Capacity = stage.Capacity, Count = count });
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

        return snapshot;
    }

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

    public async ValueTask DisposeAsync()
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
}
