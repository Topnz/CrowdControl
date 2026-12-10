namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// The participants in one grid cell. X counts eastwards and Y northwards from the grid origin.
/// </summary>
public class GridCell
{
    /// <summary>The cell's column, counted east from the grid's origin.</summary>
    public int X { get; set; }
    /// <summary>The cell's row, counted north from the grid's origin.</summary>
    public int Y { get; set; }
    /// <summary>The number of participants in the cell.</summary>
    public int Count { get; set; }
}
