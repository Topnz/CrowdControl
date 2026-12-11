namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// Where the dashboard's data comes from, so it can be tested without starting the whole system.
/// Chosen with ?feed=real|sim|fake in the address and remembered in the browser, so it survives
/// clicking around. The fourth test mode, a simulated festival through the whole pipeline, is the
/// separate tool in tools/participant-simulator and runs with <see cref="Real"/>.
/// </summary>
public enum DataMode
{
    // Events, zones and positions from the Api (SignalR); needs the whole system
    Real,
    // Events and zones from the Api, positions made up in the dashboard for every running event;
    // needs only the Api
    SimulatedPositions,
    // Everything made up in the dashboard (the fake Smukfest); needs nothing
    AllFake
}

/// <summary>Reads, chooses and describes the <see cref="DataMode"/>.</summary>
public static class DataModes
{
    /// <summary>The query parameter: ?feed=real, ?feed=sim or ?feed=fake.</summary>
    public const string QueryName = "feed";

    /// <summary>The key the chosen mode is remembered under in the browser's localStorage.</summary>
    public const string StorageKey = "crowdcontrol.feed";

    /// <summary>The mode an address asks for, or null if it does not say (or says something unknown).</summary>
    public static DataMode? FromAddress(string address)
    {
        int start = address.IndexOf('?');
        if (start < 0)
        {
            return null;
        }
        int fragment = address.IndexOf('#', start);
        string query = fragment < 0 ? address[(start + 1)..] : address[(start + 1)..fragment];

        DataMode? mode = null;
        foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = pair.IndexOf('=');
            string name = equals < 0 ? pair : pair[..equals];
            if (string.Equals(Uri.UnescapeDataString(name), QueryName, StringComparison.OrdinalIgnoreCase))
            {
                mode = FromValue(equals < 0 ? "" : Uri.UnescapeDataString(pair[(equals + 1)..]));
            }
        }
        return mode;
    }

    /// <summary>
    /// True for the pages whose data depends on the mode: an event (Active Event and its zones),
    /// its history, and creating or editing an event. Only these show ?feed= in the address; on
    /// the others (Home, Settings, Sign In, …) it would only be noise.
    /// </summary>
    /// <param name="relativePath">The path relative to the dashboard's base, e.g. "events/{id}".</param>
    public static bool BelongsInAddress(string relativePath)
    {
        string path = relativePath.Split('?', '#')[0].Trim('/').ToLowerInvariant();
        return (path.StartsWith("events/") && path != "events/not-found")
            || path.StartsWith("history/")
            || path.StartsWith("edit-event/")
            || path == "create-event";
    }

    /// <summary>
    /// The address as it should be shown: with ?feed= set to <paramref name="mode"/> on the pages
    /// where it matters (<see cref="BelongsInAddress"/>), without it elsewhere.
    /// </summary>
    public static string AddressFor(string address, string relativePath, DataMode mode) =>
        BelongsInAddress(relativePath) ? WithMode(address, mode) : WithoutMode(address);

    /// <summary>
    /// The address with ?feed= set to <paramref name="mode"/>: added if missing, replaced if it
    /// says another mode, other parameters and the #fragment kept.
    /// </summary>
    public static string WithMode(string address, DataMode mode) =>
        SetFeed(address, $"{QueryName}={ToValue(mode)}");

    /// <summary>The address without ?feed=, other parameters and the #fragment kept.</summary>
    public static string WithoutMode(string address) => SetFeed(address, null);

    private static string SetFeed(string address, string? feed)
    {
        int hash = address.IndexOf('#');
        string fragment = hash < 0 ? "" : address[hash..];
        string withoutFragment = hash < 0 ? address : address[..hash];
        int question = withoutFragment.IndexOf('?');
        string path = question < 0 ? withoutFragment : withoutFragment[..question];
        IEnumerable<string> others = question < 0
            ? []
            : withoutFragment[(question + 1)..]
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Where(pair => !string.Equals(Uri.UnescapeDataString(pair.Split('=')[0]), QueryName, StringComparison.OrdinalIgnoreCase));
        string query = string.Join('&', feed is null ? others : others.Append(feed));
        return query.Length == 0 ? $"{path}{fragment}" : $"{path}?{query}{fragment}";
    }

    /// <summary>The mode for a stored or query value ("real", "sim", "fake"), or null if unknown.</summary>
    public static DataMode? FromValue(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "real" => DataMode.Real,
        "sim" => DataMode.SimulatedPositions,
        "fake" => DataMode.AllFake,
        _ => null
    };

    /// <summary>The value written in the address and in the browser's storage.</summary>
    public static string ToValue(DataMode mode) => mode switch
    {
        DataMode.Real => "real",
        DataMode.SimulatedPositions => "sim",
        DataMode.AllFake => "fake",
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    /// <summary>
    /// The mode to use: what the address asks for, else what was remembered, else
    /// <see cref="DataMode.Real"/>. The address wins, so a link with ?feed=… always works.
    /// </summary>
    public static DataMode Choose(DataMode? fromAddress, DataMode? remembered) =>
        fromAddress ?? remembered ?? DataMode.Real;

    /// <summary>True when events and zones come from the Api (every mode but <see cref="DataMode.AllFake"/>).</summary>
    public static bool UsesApi(DataMode mode) => mode != DataMode.AllFake;

    /// <summary>True when positions are made up in the dashboard instead of coming over SignalR.</summary>
    public static bool SimulatesPositions(DataMode mode) => mode != DataMode.Real;
}
