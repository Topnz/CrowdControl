namespace CrowdControl.Api.Contracts;

/// <summary>One grid cell with participants in a heatmap snapshot (Cell in HeatmapSnapshot.v1.json).</summary>
public class CellDto
{
    /// <summary>The cell's column, counted east from the event area's south-west corner.</summary>
    public int X { get; set; }
    /// <summary>The cell's row, counted north from the event area's south-west corner.</summary>
    public int Y { get; set; }
    /// <summary>The number of participants in the cell.</summary>
    public int Count { get; set; }
}
