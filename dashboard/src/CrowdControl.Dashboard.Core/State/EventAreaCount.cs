using System.Globalization;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// The number of participants in the whole event area on Active Event: in the live status
/// ("Participants in event area: 812") and as the area's label on the map ("Event area 812", ID-20).
/// </summary>
public static class EventAreaCount
{
    /// <summary>
    /// The sum of the snapshot's cells. Each participant is in one cell, at their latest position
    /// (ID-26), so the sum is the event's participants now. HeatmapSnapshot v1 has no total of its own.
    /// </summary>
    public static int Participants(HeatmapSnapshotDto snapshot) => snapshot.Cells.Sum(cell => cell.Count);

    /// <summary>The count with thousands separators, e.g. "1,600".</summary>
    public static string Format(int participants) => participants.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The area's label on the map, e.g. "Event area 1,600".</summary>
    public static string Label(HeatmapSnapshotDto snapshot) => $"Event area {Format(Participants(snapshot))}";
}
