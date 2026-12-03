using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// The festival the simulator creates: the same made-up Smukfest in Skanderborg Dyrehave as the
/// dashboard's fake data (dashboard/…/Adapters/FakeSmukfest.cs, copied, since the solutions share
/// no code), so the map looks the same in every test mode. The area and the stages' positions are
/// invented; the stage names are Smukfest's. No capacities: the contract has none yet (ID-27).
/// </summary>
public static class Festival
{
    public static IReadOnlyList<GeoPointDto> Area { get; } = Rectangle(56.0285, 56.0345, 9.9330, 9.9480);

    public static IReadOnlyList<(string Name, IReadOnlyList<GeoPointDto> Area)> Stages { get; } =
    [
        ("Bøgescenerne", Rectangle(56.0300, 56.0322, 9.9350, 9.9395)),
        ("Teltet", Rectangle(56.0328, 56.0338, 9.9405, 9.9425)),
        ("Stjernescenen", Rectangle(56.0295, 56.0310, 9.9420, 9.9450)),
        ("The Hood", Rectangle(56.0315, 56.0325, 9.9440, 9.9462)),
        ("Udsigten", Rectangle(56.0333, 56.0342, 9.9345, 9.9365))
    ];

    /// <summary>The festival's name, with the time, so two runs never share name and start time.</summary>
    public static string NameAt(DateTimeOffset start) => $"Simuleret festival {start.ToLocalTime():yyyy-MM-dd HH:mm:ss}";

    private static IReadOnlyList<GeoPointDto> Rectangle(double south, double north, double west, double east) =>
    [
        new GeoPointDto(south, west),
        new GeoPointDto(north, west),
        new GeoPointDto(north, east),
        new GeoPointDto(south, east)
    ];
}
