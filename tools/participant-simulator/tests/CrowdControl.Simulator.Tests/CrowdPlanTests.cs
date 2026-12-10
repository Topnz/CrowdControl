using CrowdControl.Simulator.Contracts;
using CrowdControl.Simulator.Simulation;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// The participants spread by the zones' capacities: each zone with a capacity holds about its
/// level, a zone inside another one also counts there, roamers keep out of the zones with a
/// capacity, and too few participants lower every zone alike.
/// </summary>
public class CrowdPlanTests
{
    private static readonly GeoPointDto Corner = new GeoPointDto(56.03, 9.93);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    [Fact]
    public void Zones_HoldAboutTheirLevelOfTheCapacity()
    {
        // Twelve 60 x 60 m zones in a 1 x 1 km area, 3 m GPS error aside
        List<ZoneDto> zones = Enumerable.Range(0, 12)
            .Select(i => Zone($"Zone {i}", 100 + i % 4 * 220, 100 + i / 4 * 250, 60, 60, capacity: 150))
            .ToList();
        CrowdPlan plan = CrowdPlan.For(Event(zones), null);

        Dictionary<ZoneDto, List<double>> shares = Run(plan, sends: 240, from: 60);

        foreach (ZonePlan zone in plan.Zones)
        {
            double average = shares[zone.Zone].Average();
            Assert.True(Math.Abs(average - zone.Level) < 0.08,
                $"{zone.Zone.Name} held {average:P0} of its capacity on average, its level is {zone.Level:P0}");
        }
    }

    [Fact]
    public void Zones_SwingAroundTheirLevel()
    {
        ZoneDto zone = Zone("Stage", 300, 300, 120, 120, capacity: 400);
        CrowdPlan plan = CrowdPlan.For(Event([zone]), null);

        List<double> shares = Run(plan, sends: 240, from: 60)[zone];

        // The swing is 4-8 % of the capacity each way; walking in and out softens it
        Assert.True(shares.Max() - shares.Min() > 0.03, $"The count only went from {shares.Min():P0} to {shares.Max():P0}");
    }

    [Fact]
    public void ZoneInsideAnother_CountsInBoth()
    {
        ZoneDto stage = Zone("Stage", 300, 300, 200, 150, capacity: 1000);
        ZoneDto front = Zone("Stage front", 340, 340, 80, 50, capacity: 200);
        CrowdPlan plan = CrowdPlan.For(Event([stage, front]), null);
        ZonePlan stagePlan = plan.Zones.Single(zone => zone.Zone == stage);
        ZonePlan frontPlan = plan.Zones.Single(zone => zone.Zone == front);

        Dictionary<ZoneDto, List<double>> shares = Run(plan, sends: 240, from: 60);

        Assert.Equal([frontPlan], stagePlan.Inner);
        Assert.Equal([stagePlan], frontPlan.Outer);
        // The stage's own participants make up the rest, so the stage still holds its level
        // unless its front alone brings more
        double expected = Math.Max(stagePlan.Level, frontPlan.Level * 200 / 1000);
        Assert.True(Math.Abs(shares[stage].Average() - expected) < 0.08,
            $"The stage held {shares[stage].Average():P0}, expected about {expected:P0}");
        Assert.True(Math.Abs(shares[front].Average() - frontPlan.Level) < 0.1,
            $"The front held {shares[front].Average():P0}, its level is {frontPlan.Level:P0}");
    }

    [Fact]
    public void Roamers_KeepOutOfZonesWithACapacity()
    {
        List<ZoneDto> zones =
        [
            Zone("Bar", 200, 200, 100, 100, capacity: 50),
            Zone("Camp", 500, 500, 200, 200, capacity: 50),
            Zone("Lawn", 700, 200, 150, 150, capacity: null)
        ];
        CrowdPlan plan = CrowdPlan.For(Event(zones), 2000);
        List<Participant> roamers = plan.CreateParticipants(new Random(5), TimeSpan.Zero)
            .Where(participant => participant.Home is null)
            .ToList();

        // Only while walking through one, as people do: the two zones cover 5 % of the area, so
        // roamers who also stopped there would put more than 5 % in them on average
        List<double> inZones = [];
        for (int send = 0; send < 60; send++)
        {
            roamers.ForEach(roamer => roamer.Move(Interval, Interval * send));
            inZones.Add((double)roamers.Count(roamer =>
                zones.Take(2).Any(zone => Geo.Contains(zone.Area, roamer.Position.Latitude, roamer.Position.Longitude))) / roamers.Count);
        }
        Assert.True(inZones.Average() < 0.035, $"{inZones.Average():P1} of the roamers were in a zone with a capacity on average");
        // Some of them gather on the lawn, the zone without a capacity
        Assert.Contains(roamers, roamer => Geo.Contains(zones[2].Area, roamer.Position.Latitude, roamer.Position.Longitude));
    }

    [Fact]
    public void Auto_GivesEnoughForEveryLevelAndAFifthRoaming()
    {
        List<ZoneDto> zones = Enumerable.Range(0, 10).Select(i => Zone($"Zone {i}", 50 + i * 90, 400, 60, 60, capacity: 1000)).ToList();

        CrowdPlan plan = CrowdPlan.For(Event(zones), null);

        Assert.False(plan.ScaledDown);
        Assert.All(plan.Zones, zone => Assert.True(zone.Assigned >= (zone.Level + zone.Swing) * zone.Capacity));
        Assert.InRange((double)plan.Roamers / plan.Participants, 0.19, 0.21);
    }

    [Fact]
    public void TooFewParticipants_LowerEveryZoneAlike()
    {
        List<ZoneDto> zones = Enumerable.Range(0, 10).Select(i => Zone($"Zone {i}", 50 + i * 90, 400, 60, 60, capacity: 1000)).ToList();

        CrowdPlan plan = CrowdPlan.For(Event(zones), 2000);

        Assert.True(plan.ScaledDown);
        Assert.Equal(2000, plan.Participants);
        Assert.InRange(plan.Homed, 1500, 1610);
        Assert.Single(plan.Zones.Select(zone => zone.Scale).Distinct());
    }

    // Churn: the share of phones sharing swings between 93 % and 99 %, and a phone that comes back
    // has a new session, as after a new consent in the app
    [Fact]
    public void Churn_PhonesComeAndGoWithNewSessions()
    {
        CrowdPlan plan = CrowdPlan.For(Event([Zone("Stage", 300, 300, 120, 120, capacity: 400)]), 3000);
        List<Participant> participants = plan.CreateParticipants(new Random(11), TimeSpan.Zero);
        HashSet<Guid> sessions = participants.Select(participant => participant.SessionId).ToHashSet();
        List<double> sharing = [];

        // An hour of sends every 10 s
        for (int send = 1; send <= 360; send++)
        {
            participants.ForEach(participant => participant.Shares(Interval * send, Interval));
            participants.ForEach(participant => sessions.Add(participant.SessionId));
            sharing.Add((double)participants.Count(participant => !participant.IsAway) / participants.Count);
        }

        Assert.InRange(sharing.Min(), 0.90, 0.97);
        Assert.InRange(sharing.Max(), 0.97, 1.0);
        Assert.True(sessions.Count > participants.Count * 1.1, $"Only {sessions.Count - participants.Count} new sessions in an hour");
    }

    [Fact]
    public void NoChurn_EveryPhoneSharesEverySend()
    {
        CrowdPlan plan = CrowdPlan.For(Event([Zone("Stage", 300, 300, 120, 120, capacity: 400)]), 500, churn: false);
        List<Participant> participants = plan.CreateParticipants(new Random(12), TimeSpan.Zero);
        List<Guid> sessions = participants.Select(participant => participant.SessionId).ToList();

        for (int send = 1; send <= 100; send++)
        {
            Assert.All(participants, participant => Assert.True(participant.Shares(Interval * send, Interval)));
        }
        Assert.Equal(sessions, participants.Select(participant => participant.SessionId));
    }

    [Fact]
    public void Profiles_CoverEveryCapacityLevel()
    {
        List<double> levels = Enumerable.Range(0, 500).Select(_ => ZonePlan.ProfileFor(Guid.NewGuid()).Level).ToList();

        Assert.Contains(levels, level => level < 0.9);
        Assert.Contains(levels, level => level == 0.9);
        Assert.Contains(levels, level => level == 1.0);
        Assert.Contains(levels, level => level > 1.0);
    }

    // Lets the plan's participants send every 10 s and returns each zone's count as a share of its
    // capacity after send number "from", counted from the reported positions like processing-server
    private static Dictionary<ZoneDto, List<double>> Run(CrowdPlan plan, int sends, int from)
    {
        Random random = new Random(7);
        List<Participant> participants = plan.CreateParticipants(random, TimeSpan.Zero);
        Dictionary<ZoneDto, List<double>> shares = plan.Event.Zones.ToDictionary(zone => zone, _ => new List<double>());
        for (int send = 1; send <= sends; send++)
        {
            // Like FestivalRun: everyone walks, only the phones that share this time report
            List<PositionRequestDto> reports = [];
            foreach (Participant participant in participants)
            {
                participant.Move(Interval, Interval * send);
                if (participant.Shares(Interval * send, Interval))
                {
                    reports.Add(participant.Report(plan.Event.EventId, DateTimeOffset.UtcNow));
                }
            }
            if (send < from)
            {
                continue;
            }
            foreach (ZoneDto zone in plan.Event.Zones.Where(zone => zone.Capacity is not null))
            {
                int count = reports.Count(report => Geo.Contains(zone.Area, report.Latitude, report.Longitude));
                shares[zone].Add((double)count / zone.Capacity!.Value);
            }
        }
        return shares;
    }

    private static EventDto Event(IReadOnlyList<ZoneDto> zones) =>
        new EventDto(Guid.NewGuid(), "Test", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(2), 10,
            Rectangle(0, 0, 1000, 1000), zones);

    private static ZoneDto Zone(string name, double east, double north, double width, double height, int? capacity) =>
        new ZoneDto(Guid.NewGuid(), name, Rectangle(east, north, width, height), capacity);

    // A rectangle the given metres east and north of the area's south-west corner
    private static IReadOnlyList<GeoPointDto> Rectangle(double east, double north, double width, double height)
    {
        GeoPointDto southWest = Geo.Move(Corner, north, east);
        GeoPointDto northEast = Geo.Move(Corner, north + height, east + width);
        return
        [
            new GeoPointDto(southWest.Latitude, southWest.Longitude),
            new GeoPointDto(northEast.Latitude, southWest.Longitude),
            new GeoPointDto(northEast.Latitude, northEast.Longitude),
            new GeoPointDto(southWest.Latitude, northEast.Longitude)
        ];
    }
}
