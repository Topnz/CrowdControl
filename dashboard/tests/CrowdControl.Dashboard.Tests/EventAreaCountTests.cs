using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Active Event shows the participants in the whole event area, the sum of the snapshot's cells:
/// each participant is in one cell, at their latest position (ID-20, ID-26).
/// </summary>
public class EventAreaCountTests
{
    [Fact]
    public void Participants_IsTheSumOfTheCells()
    {
        HeatmapSnapshotDto snapshot = Snapshot(
            new CellDto { X = 0, Y = 0, Count = 3 },
            new CellDto { X = 4, Y = 2, Count = 5 },
            new CellDto { X = 7, Y = 1, Count = 1 });

        Assert.Equal(9, EventAreaCount.Participants(snapshot));
    }

    // A running event without positions has no cells (ID-26)
    [Fact]
    public void Participants_WithoutCells_IsZero()
    {
        Assert.Equal(0, EventAreaCount.Participants(Snapshot()));
        Assert.Equal("Event area 0", EventAreaCount.Label(Snapshot()));
    }

    [Fact]
    public void Label_HasThousandsSeparators()
    {
        HeatmapSnapshotDto snapshot = Snapshot(
            new CellDto { X = 0, Y = 0, Count = 1000 },
            new CellDto { X = 1, Y = 0, Count = 600 });

        Assert.Equal("Event area 1,600", EventAreaCount.Label(snapshot));
        Assert.Equal("1,600", EventAreaCount.Format(1600));
    }

    private static HeatmapSnapshotDto Snapshot(params CellDto[] cells) =>
        new HeatmapSnapshotDto { EventName = "Event", Cells = cells.ToList() };
}
