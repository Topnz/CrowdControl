namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// The <see cref="DataMode"/> the dashboard runs in. A singleton, set once at startup in
/// Program.cs (from ?feed=… or the browser's memory) before any page resolves a data source, so
/// every page uses the same mode however the user navigates.
/// </summary>
public class CurrentDataMode
{
    /// <summary>The chosen mode; Real until Program.cs sets it.</summary>
    public DataMode Mode { get; set; } = DataMode.Real;
}
