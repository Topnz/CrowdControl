using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.MonitorEvent;

/// <summary>
/// LiveEventMonitor builds one snapshot per running event from each participant's latest
/// position, so a zone created during the event is counted at once (ID-26).
/// </summary>
public class LiveEventMonitorTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc);

    private readonly LiveEventMonitor _monitor = new LiveEventMonitor();

    [Fact]
    public void TakeSnapshots_ZoneAddedAfterThePositionsArrived_CountsTheParticipantsAlreadyInside()
    {
        Event running = RunningEvent();
        _monitor.EventChanged(running);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.003, 12.003), Now);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.008, 12.008), Now);

        running.AddZone(new Zone(Guid.NewGuid(), "Ny zone", Rectangle(55.000, 55.005, 12.000, 12.005)));
        _monitor.EventChanged(running);

        ZoneCount zone = Assert.Single(Assert.Single(_monitor.TakeSnapshots(Now)).Zones);
        Assert.Equal("Ny zone", zone.Name);
        Assert.Equal(2, zone.Count);
    }

    [Fact]
    public void TakeSnapshots_ParticipantWithSeveralPositions_CountsOnceWhereTheyAreNow()
    {
        Event running = RunningEvent();
        running.AddZone(new Zone(Guid.NewGuid(), "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005)));
        running.AddZone(new Zone(Guid.NewGuid(), "Scene B", Rectangle(55.006, 55.010, 12.006, 12.010)));
        _monitor.EventChanged(running);
        Guid participant = Guid.NewGuid();

        _monitor.Add(running.Id, participant, Point(55.002, 12.002), Now.AddSeconds(-20));
        _monitor.Add(running.Id, participant, Point(55.002, 12.002), Now.AddSeconds(-10));
        _monitor.Add(running.Id, participant, Point(55.008, 12.008), Now);

        HeatmapSnapshot snapshot = Assert.Single(_monitor.TakeSnapshots(Now));
        Assert.Equal(0, snapshot.Zones.Single(zone => zone.Name == "Scene A").Count);
        Assert.Equal(1, snapshot.Zones.Single(zone => zone.Name == "Scene B").Count);
        Assert.Equal(1, Assert.Single(snapshot.Cells).Count);
    }

    [Fact]
    public void TakeSnapshots_CalledAgain_DoesNotAddUp()
    {
        Event running = RunningEvent();
        _monitor.EventChanged(running);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        _monitor.TakeSnapshots(Now);
        HeatmapSnapshot second = Assert.Single(_monitor.TakeSnapshots(Now.AddSeconds(3)));

        Assert.Equal(1, Assert.Single(second.Cells).Count);
    }

    // Send interval 10 s, so the window is the minimum of 30 s
    [Fact]
    public void TakeSnapshots_PositionOlderThanTheWindow_IsNoLongerCounted()
    {
        Event running = RunningEvent(sendInterval: 10);
        _monitor.EventChanged(running);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now.AddSeconds(-31));
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.008, 12.008), Now.AddSeconds(-30));

        HeatmapSnapshot snapshot = Assert.Single(_monitor.TakeSnapshots(Now));

        GridCell cell = Assert.Single(snapshot.Cells);
        Assert.Equal(1, cell.Count);
    }

    // A phone that sends every 5 minutes must not disappear between two positions
    [Fact]
    public void WindowFor_LongSendInterval_IsTwoIntervals()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), LiveEventMonitor.WindowFor(RunningEvent(sendInterval: 300)));
        Assert.Equal(LiveEventMonitor.MinimumWindow, LiveEventMonitor.WindowFor(RunningEvent(sendInterval: 1)));
    }

    // Zones may overlap (ID-25, decision 3)
    [Fact]
    public void TakeSnapshots_ParticipantInOverlappingZones_CountsInBoth()
    {
        Event running = RunningEvent();
        running.AddZone(new Zone(Guid.NewGuid(), "Pladsen", Rectangle(55.000, 55.010, 12.000, 12.010)));
        running.AddZone(new Zone(Guid.NewGuid(), "Foran scenen", Rectangle(55.000, 55.005, 12.000, 12.005)));
        _monitor.EventChanged(running);

        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        Assert.All(Assert.Single(_monitor.TakeSnapshots(Now)).Zones, zone => Assert.Equal(1, zone.Count));
    }

    [Fact]
    public void TakeSnapshots_RunningEventWithoutPositions_GivesZoneCountsOfZero()
    {
        Event running = RunningEvent();
        running.AddZone(new Zone(Guid.NewGuid(), "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005), 500));
        _monitor.EventChanged(running);

        HeatmapSnapshot snapshot = Assert.Single(_monitor.TakeSnapshots(Now));

        Assert.Equal("Roskilde", snapshot.EventName);
        Assert.Empty(snapshot.Cells);
        ZoneCount zone = Assert.Single(snapshot.Zones);
        Assert.Equal(0, zone.Count);
        Assert.Equal(500, zone.Capacity);
    }

    [Fact]
    public void TakeSnapshots_OneSnapshotPerRunningEvent_WithItsOwnPositions()
    {
        Event first = RunningEvent("Roskilde");
        Event second = RunningEvent("Smukfest");
        _monitor.EventChanged(first);
        _monitor.EventChanged(second);
        _monitor.Add(first.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);
        _monitor.Add(second.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);
        _monitor.Add(second.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        IReadOnlyList<HeatmapSnapshot> snapshots = _monitor.TakeSnapshots(Now);

        Assert.Equal(2, snapshots.Count);
        Assert.Equal(1, Assert.Single(snapshots.Single(s => s.EventName == "Roskilde").Cells).Count);
        Assert.Equal(2, Assert.Single(snapshots.Single(s => s.EventName == "Smukfest").Cells).Count);
    }

    // ID-20: each snapshot has only its own event's zones, in the event's order, also when another
    // running event has zones of its own
    [Fact]
    public void TakeSnapshots_TwoRunningEvents_EachSnapshotHasOnlyItsOwnZones()
    {
        Event first = RunningEvent("Roskilde");
        first.AddZone(new Zone(Guid.NewGuid(), "Orange Scene", Rectangle(55.000, 55.005, 12.000, 12.005), 500));
        first.AddZone(new Zone(Guid.NewGuid(), "Arena", Rectangle(55.005, 55.010, 12.005, 12.010)));
        Event second = RunningEvent("Smukfest");
        second.AddZone(new Zone(Guid.NewGuid(), "Bøgescenen", Rectangle(55.000, 55.010, 12.000, 12.010), 6000));
        _monitor.EventChanged(first);
        _monitor.EventChanged(second);

        IReadOnlyList<HeatmapSnapshot> snapshots = _monitor.TakeSnapshots(Now);

        Assert.Equal(["Orange Scene", "Arena"],
            snapshots.Single(s => s.EventName == "Roskilde").Zones.Select(zone => zone.Name));
        Assert.Equal(["Bøgescenen"],
            snapshots.Single(s => s.EventName == "Smukfest").Zones.Select(zone => zone.Name));
    }

    // ID-20: two events on the same ground (e.g. one after the other's set-up, or a test event on
    // top of a real one). A participant of one event standing in the other event's zone is only
    // counted in their own event's snapshot.
    [Fact]
    public void TakeSnapshots_ParticipantInsideAnotherEventsZone_CountsOnlyInTheirOwnEvent()
    {
        Event first = RunningEvent("Roskilde");
        first.AddZone(new Zone(Guid.NewGuid(), "Pladsen", Rectangle(55.000, 55.010, 12.000, 12.010)));
        Event second = RunningEvent("Smukfest");
        second.AddZone(new Zone(Guid.NewGuid(), "Bøgescenen", Rectangle(55.000, 55.005, 12.000, 12.005)));
        _monitor.EventChanged(first);
        _monitor.EventChanged(second);

        // Inside both "Pladsen" (Roskilde) and "Bøgescenen" (Smukfest), but sent for Roskilde
        _monitor.Add(first.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        IReadOnlyList<HeatmapSnapshot> snapshots = _monitor.TakeSnapshots(Now);

        HeatmapSnapshot roskilde = snapshots.Single(s => s.EventName == "Roskilde");
        HeatmapSnapshot smukfest = snapshots.Single(s => s.EventName == "Smukfest");
        Assert.Equal(1, Assert.Single(roskilde.Zones).Count);
        Assert.Equal(0, Assert.Single(smukfest.Zones).Count);
        Assert.Empty(smukfest.Cells);
    }

    [Fact]
    public void TakeSnapshots_UpcomingEvent_GivesNoSnapshot()
    {
        Event upcoming = new Event("Roskilde 2027", Now.AddDays(1), Now.AddDays(2), 10, Rectangle(55.000, 55.010, 12.000, 12.010));
        upcoming.AssignId(Guid.NewGuid());
        _monitor.EventChanged(upcoming);

        Assert.Empty(_monitor.TakeSnapshots(Now));
    }

    [Fact]
    public void TakeSnapshots_EndedEvent_GivesNoSnapshotAndLaterPositionsAreIgnored()
    {
        Event running = RunningEvent();
        _monitor.EventChanged(running);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        Assert.Empty(_monitor.TakeSnapshots(running.EndTime));

        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), running.EndTime);
        Assert.Empty(_monitor.EventIdsWithoutEvent());
    }

    [Fact]
    public void EventDeleted_GivesNoSnapshot()
    {
        Event running = RunningEvent();
        _monitor.EventChanged(running);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        _monitor.EventDeleted(running.Id);

        Assert.Empty(_monitor.TakeSnapshots(Now));
        Assert.Empty(_monitor.EventIdsWithoutEvent());
    }

    // After an Api restart the monitor knows no events, only the positions that arrive
    [Fact]
    public void EventIdsWithoutEvent_PositionsForAnEventNotLoaded_AreListedUntilTheEventIsGiven()
    {
        Event running = RunningEvent();
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), Now);

        Assert.Equal(running.Id, Assert.Single(_monitor.EventIdsWithoutEvent()));
        Assert.Empty(_monitor.TakeSnapshots(Now));

        _monitor.EventChanged(running);

        Assert.Empty(_monitor.EventIdsWithoutEvent());
        Assert.Equal(1, Assert.Single(Assert.Single(_monitor.TakeSnapshots(Now)).Cells).Count);
    }

    // E.g. ingestion's demo event, which is not in main-db
    [Fact]
    public void Ignore_EventNotInMainDb_DropsItsPositionsAndIgnoresNewOnes()
    {
        Guid unknownEventId = Guid.NewGuid();
        _monitor.Add(unknownEventId, Guid.NewGuid(), Point(55.002, 12.002), Now);

        _monitor.Ignore(unknownEventId);
        _monitor.Add(unknownEventId, Guid.NewGuid(), Point(55.002, 12.002), Now);

        Assert.Empty(_monitor.EventIdsWithoutEvent());
        Assert.Empty(_monitor.TakeSnapshots(Now));
    }

    private static Event RunningEvent(string name = "Roskilde", int sendInterval = 10)
    {
        Event running = new Event(name, Now.AddHours(-1), Now.AddHours(1), sendInterval,
            Rectangle(55.000, 55.010, 12.000, 12.010));
        running.AssignId(Guid.NewGuid());
        return running;
    }

    private static GeoPoint Point(double latitude, double longitude) =>
        new GeoPoint { Latitude = latitude, Longitude = longitude };

    private static Boundary Rectangle(double south, double north, double west, double east) => new Boundary(
    [
        Point(south, west),
        Point(south, east),
        Point(north, east),
        Point(north, west)
    ]);
}
