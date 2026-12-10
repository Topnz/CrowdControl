namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>A grid cell in HeatmapSnapshot v1: its column (X), row (Y) and participants.</summary>
public class CellDto
{
    /// <summary>The cell's column, counted east from the grid's origin.</summary>
    public int X { get; set; }
    /// <summary>The cell's row, counted north from the grid's origin.</summary>
    public int Y { get; set; }
    /// <summary>The participants in the cell.</summary>
    public int Count { get; set; }
}
