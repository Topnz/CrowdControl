using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// The festival the simulator creates: the same made-up Smukfest in Skanderborg Dyrehave as the
/// dashboard's fake data (dashboard/…/Adapters/FakeSmukfest.cs, copied, since the solutions share
/// no code), so the map looks the same in every test mode. The area and the stages' positions are
/// invented; the stage names are Smukfest's.
/// <para>
/// Capacities (ID-27) are a share of the run's participants, so every run shows each level
/// whatever --participants is: a participant heads for a stage 70 % of the time, so a stage holds
/// roughly 14–18 % of them. Bøgescenerne is then around 90 % (amber), Teltet over capacity (red),
/// Stjernescenen and The Hood have room, and Udsigten has no capacity, as in FakeSmukfest.
/// </para>
/// </summary>
public static class Festival
{
    /// <summary>The festival's area, roughly the size of a festival site.</summary>
    public static IReadOnlyList<GeoPointDto> Area { get; } = Rectangle(56.0285, 56.0345, 9.9330, 9.9480);

    /// <summary>
    /// The stages: each one's name, area and capacity as a share of the participants (null for none).
    /// </summary>
    public static IReadOnlyList<(string Name, IReadOnlyList<GeoPointDto> Area, double? CapacityShare)> Stages { get; } =
    [
        ("Bøgescenerne", Rectangle(56.0300, 56.0322, 9.9350, 9.9395), 0.17),
        ("Teltet", Rectangle(56.0328, 56.0338, 9.9405, 9.9425), 0.12),
        ("Stjernescenen", Rectangle(56.0295, 56.0310, 9.9420, 9.9450), 0.30),
        ("The Hood", Rectangle(56.0315, 56.0325, 9.9440, 9.9462), 0.22),
        ("Udsigten", Rectangle(56.0333, 56.0342, 9.9345, 9.9365), null)
    ];

    /// <summary>A stage's capacity for a run with this many participants (at least 1), or null for none.</summary>
    public static int? CapacityFor(double? share, int participants) =>
        share is double value ? Math.Max(1, (int)Math.Round(value * participants)) : null;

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
