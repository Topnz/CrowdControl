using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.RecordHistory;

/// <summary>
/// ID-37: RecordHistoryService stores the live counts (LiveEventMonitor, the same rule as the live
/// overview) once per send interval, at the event's start time plus a whole number of intervals.
/// </summary>
public class RecordHistoryServiceTests
{
    // The event starts at 12:00:00 and sends every 30 seconds, so its moments are 12:00:00, 12:00:30, …
    private static readonly DateTime Start = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);
    private const int SendInterval = 30;

    private readonly LiveEventMonitor _monitor = new LiveEventMonitor();
    private readonly HistorySlots _slots = new HistorySlots();
    private readonly FakeHistoryRepository _repository = new FakeHistoryRepository();
    private readonly RecordHistoryService _service;

    public RecordHistoryServiceTests()
    {
        _service = new RecordHistoryService(_monitor, _slots, _repository);
        // The recorder has been running since before the event, so it is not warming up
        _slots.NoteTick(Start.AddHours(-1));
    }

    [Fact]
    public async Task RecordAsync_RunningEvent_StoresTheCountsAtTheMomentNotAtTheTick()
    {
        Event running = MonitoredEvent();
        Zone zone = AddZone(running, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        DateTime now = Start.AddMinutes(10).AddSeconds(17);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), now.AddSeconds(-5));
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.008, 12.008), now.AddSeconds(-5));

        int saved = await _service.RecordAsync(now, CancellationToken.None);

        Assert.Equal(1, saved);
        DateTime moment = Start.AddMinutes(10);
        HistoryEntry eventEntry = Assert.Single(_repository.EventEntries);
        Assert.Equal((running.Id, moment, 2), (eventEntry.EventId, eventEntry.Timestamp, eventEntry.ParticipantCount));
        ZoneHistoryEntry zoneEntry = Assert.Single(_repository.ZoneEntries);
        Assert.Equal((zone.Id, moment, 1), (zoneEntry.ZoneId, zoneEntry.Timestamp, zoneEntry.ParticipantCount));
    }

    [Fact]
    public async Task RecordAsync_SameMomentTwice_StoresItOnce()
    {
        Event running = MonitoredEvent();

        await _service.RecordAsync(Start.AddSeconds(31), CancellationToken.None);
        int second = await _service.RecordAsync(Start.AddSeconds(32), CancellationToken.None);

        Assert.Equal(0, second);
        Assert.Equal(Start.AddSeconds(30), Assert.Single(_repository.EventEntries).Timestamp);
    }

    [Fact]
    public async Task RecordAsync_EverySecondForTwoMinutes_StoresOncePerSendInterval()
    {
        MonitoredEvent();

        for (int second = 0; second < 120; second++)
        {
            await _service.RecordAsync(Start.AddSeconds(second), CancellationToken.None);
        }

        Assert.Equal(
            [Start, Start.AddSeconds(30), Start.AddSeconds(60), Start.AddSeconds(90)],
            _repository.EventEntries.Select(entry => entry.Timestamp));
    }

    // A running event without participants is stored as 0, so the History page can tell "empty" from "no data"
    [Fact]
    public async Task RecordAsync_NoParticipants_StoresZeroForTheEventAndEveryZone()
    {
        Event running = MonitoredEvent();
        AddZone(running, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        AddZone(running, "Scene B", Rectangle(55.006, 55.010, 12.006, 12.010));

        await _service.RecordAsync(Start.AddMinutes(1), CancellationToken.None);

        Assert.Equal(0, Assert.Single(_repository.EventEntries).ParticipantCount);
        Assert.Equal([0, 0], _repository.ZoneEntries.Select(entry => entry.ParticipantCount));
    }

    // The live rule: a participant counts once, in the zone of their latest position
    [Fact]
    public async Task RecordAsync_ParticipantWhoMovedBetweenZones_CountsOnlyWhereTheyAreNow()
    {
        Event running = MonitoredEvent();
        Zone sceneA = AddZone(running, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        Zone sceneB = AddZone(running, "Scene B", Rectangle(55.006, 55.010, 12.006, 12.010));
        DateTime now = Start.AddMinutes(5);
        Guid participant = Guid.NewGuid();
        _monitor.Add(running.Id, participant, Point(55.002, 12.002), now.AddSeconds(-20));
        _monitor.Add(running.Id, participant, Point(55.008, 12.008), now.AddSeconds(-5));

        await _service.RecordAsync(now, CancellationToken.None);

        Assert.Equal(1, Assert.Single(_repository.EventEntries).ParticipantCount);
        Assert.Equal(0, _repository.ZoneEntries.Single(entry => entry.ZoneId == sceneA.Id).ParticipantCount);
        Assert.Equal(1, _repository.ZoneEntries.Single(entry => entry.ZoneId == sceneB.Id).ParticipantCount);
    }

    // The window is 2 × the send interval (60 s here), as in the live overview
    [Fact]
    public async Task RecordAsync_ParticipantNotHeardFromWithinTheWindow_IsNotCounted()
    {
        Event running = MonitoredEvent();
        DateTime now = Start.AddMinutes(5);
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), now.AddSeconds(-61));
        _monitor.Add(running.Id, Guid.NewGuid(), Point(55.002, 12.002), now.AddSeconds(-59));

        await _service.RecordAsync(now, CancellationToken.None);

        Assert.Equal(1, Assert.Single(_repository.EventEntries).ParticipantCount);
    }

    // Right after a restart the monitor has no positions yet, so the counts would be falsely low
    [Fact]
    public async Task RecordAsync_WithinOneWindowOfTheFirstTick_StoresNothing()
    {
        HistorySlots freshSlots = new HistorySlots();
        RecordHistoryService justStarted = new RecordHistoryService(_monitor, freshSlots, _repository);
        MonitoredEvent();
        DateTime firstTick = Start.AddMinutes(10);

        await justStarted.RecordAsync(firstTick, CancellationToken.None);
        await justStarted.RecordAsync(firstTick.AddSeconds(59), CancellationToken.None);
        await justStarted.RecordAsync(firstTick.AddSeconds(60), CancellationToken.None);

        Assert.Equal(Start.AddMinutes(11), Assert.Single(_repository.EventEntries).Timestamp);
    }

    [Fact]
    public async Task RecordAsync_MomentStoredBeforeARestart_IsNotStoredAgain()
    {
        Event running = MonitoredEvent();
        DateTime moment = Start.AddMinutes(10);
        await _repository.SaveAsync([new HistoryEntry(running.Id, moment, 7)], [], CancellationToken.None);

        int saved = await _service.RecordAsync(moment.AddSeconds(5), CancellationToken.None);

        Assert.Equal(0, saved);
        Assert.Equal(7, Assert.Single(_repository.EventEntries).ParticipantCount);
    }

    [Fact]
    public async Task RecordAsync_UpcomingOrEndedEvent_StoresNothing()
    {
        Event upcoming = new Event("Kommende", Start.AddHours(1), Start.AddHours(2), SendInterval, EventArea());
        Event ended = new Event("Afsluttet", Start.AddHours(-2), Start.AddHours(-1), SendInterval, EventArea());
        foreach (Event e in new[] { upcoming, ended })
        {
            e.AssignId(Guid.NewGuid());
            _monitor.EventChanged(e);
        }

        int saved = await _service.RecordAsync(Start, CancellationToken.None);

        Assert.Equal(0, saved);
        Assert.Equal(0, _repository.SaveCalls);
    }

    // Changed from every 30 s to every 60 s at 12:10:10: 12:10:00 is not stored twice, 12:11:00 is next
    [Fact]
    public async Task RecordAsync_SendIntervalEditedDuringTheEvent_ContinuesWithTheNewStep()
    {
        Event running = MonitoredEvent();
        await _service.RecordAsync(Start.AddMinutes(10).AddSeconds(5), CancellationToken.None);

        running.Update(running.Name, running.StartTime, running.EndTime, 60, running.Perimeter);
        _monitor.EventChanged(running);
        await _service.RecordAsync(Start.AddMinutes(10).AddSeconds(40), CancellationToken.None);
        await _service.RecordAsync(Start.AddMinutes(11).AddSeconds(1), CancellationToken.None);

        Assert.Equal([Start.AddMinutes(10), Start.AddMinutes(11)], _repository.EventEntries.Select(entry => entry.Timestamp));
    }

    [Theory]
    [InlineData(30, 0, 0)]
    [InlineData(30, 29, 0)]
    [InlineData(30, 30, 30)]
    [InlineData(30, 89, 60)]
    [InlineData(600, 1199, 600)]
    public void SlotAt_IsTheStartPlusAWholeNumberOfIntervals(int interval, int secondsAfterStart, int expectedSeconds)
    {
        Event e = new Event("Test", Start, Start.AddDays(1), interval, EventArea());

        Assert.Equal(Start.AddSeconds(expectedSeconds), HistorySlots.SlotAt(e, Start.AddSeconds(secondsAfterStart)));
    }

    /// <summary>A running event from 12:00 to 18:00 that the monitor knows.</summary>
    private Event MonitoredEvent()
    {
        Event running = new Event("Roskilde", Start, Start.AddHours(6), SendInterval, EventArea());
        running.AssignId(Guid.NewGuid());
        _monitor.EventChanged(running);
        return running;
    }

    private Zone AddZone(Event target, string name, Boundary boundary)
    {
        Zone zone = new Zone(Guid.NewGuid(), name, boundary);
        target.AddZone(zone);
        _monitor.EventChanged(target);
        return zone;
    }

    private static Boundary EventArea() => Rectangle(55.000, 55.010, 12.000, 12.010);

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
