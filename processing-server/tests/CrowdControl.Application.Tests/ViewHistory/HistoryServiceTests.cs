using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.Tests.ManageEvent;
using CrowdControl.Application.Tests.RecordHistory;
using CrowdControl.Application.ViewHistory;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.ViewHistory;

/// <summary>
/// ID-37: HistoryService reads an event's stored moments in a range (the chosen hour) and the
/// highest counts in a range (the chosen day). From is included, to is not.
/// </summary>
public class HistoryServiceTests
{
    private static readonly DateTime Start = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeEventRepository _events = new FakeEventRepository();
    private readonly FakeHistoryRepository _history = new FakeHistoryRepository();
    private readonly HistoryService _service;

    public HistoryServiceTests()
    {
        _service = new HistoryService(_events, _history);
    }

    [Fact]
    public async Task GetHistoryAsync_ReturnsTheMomentsInTheRangeOldestFirstWithTheirZonesInTheEventsOrder()
    {
        Event stored = await SaveEventAsync();
        Zone sceneA = AddZone(stored, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        Zone sceneB = AddZone(stored, "Scene B", Rectangle(55.006, 55.010, 12.006, 12.010));
        // Saved newest first and zone B before zone A, so the order must come from the service
        await StoreAsync(stored, Start.AddSeconds(30), 20, (sceneB, 4), (sceneA, 6));
        await StoreAsync(stored, Start, 10, (sceneB, 2), (sceneA, 3));

        EventHistory history = await _service.GetHistoryAsync(stored.Id, Start, Start.AddMinutes(1), CancellationToken.None);

        Assert.Equal(stored.Id, history.EventId);
        Assert.Equal([Start, Start.AddSeconds(30)], history.Entries.Select(moment => moment.Timestamp));
        Assert.Equal([10, 20], history.Entries.Select(moment => moment.ParticipantCount));
        Assert.Equal([(sceneA.Id, 3), (sceneB.Id, 2)],
            history.Entries[0].Zones.Select(zone => (zone.ZoneId, zone.ParticipantCount)));
    }

    // An hour must not overlap the next: 13:00:00 belongs to 13–14, not to 12–13
    [Fact]
    public async Task GetHistoryAsync_IncludesFromButNotTo()
    {
        Event stored = await SaveEventAsync();
        await StoreAsync(stored, Start, 1);
        await StoreAsync(stored, Start.AddHours(1).AddSeconds(-30), 2);
        await StoreAsync(stored, Start.AddHours(1), 3);

        EventHistory history = await _service.GetHistoryAsync(stored.Id, Start, Start.AddHours(1), CancellationToken.None);

        Assert.Equal([1, 2], history.Entries.Select(moment => moment.ParticipantCount));
    }

    [Fact]
    public async Task GetHistoryAsync_OnlyTheEventsOwnEntries()
    {
        Event stored = await SaveEventAsync();
        Event other = await SaveEventAsync("Andet event");
        await StoreAsync(stored, Start, 1);
        await StoreAsync(other, Start, 99);

        EventHistory history = await _service.GetHistoryAsync(stored.Id, Start, Start.AddHours(1), CancellationToken.None);

        Assert.Equal(1, Assert.Single(history.Entries).ParticipantCount);
    }

    [Fact]
    public async Task GetHistoryAsync_NothingStored_ReturnsNoEntries()
    {
        Event stored = await SaveEventAsync();

        EventHistory history = await _service.GetHistoryAsync(stored.Id, Start, Start.AddHours(1), CancellationToken.None);

        Assert.Empty(history.Entries);
    }

    [Fact]
    public async Task GetPeaksAsync_ReturnsTheHighestCountsAndTheFirstMomentTheyWereReached()
    {
        Event stored = await SaveEventAsync();
        Zone sceneA = AddZone(stored, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));
        await StoreAsync(stored, Start, 10, (sceneA, 8));
        await StoreAsync(stored, Start.AddSeconds(30), 25, (sceneA, 3));
        await StoreAsync(stored, Start.AddSeconds(60), 25, (sceneA, 8));

        HistoryPeaks peaks = await _service.GetPeaksAsync(stored.Id, Start, Start.AddDays(1), CancellationToken.None);

        Assert.Equal((25, Start.AddSeconds(30)), (peaks.Event!.ParticipantCount, peaks.Event.Timestamp));
        ZoneHistoryEntry zonePeak = Assert.Single(peaks.Zones);
        Assert.Equal((sceneA.Id, 8, Start), (zonePeak.ZoneId, zonePeak.ParticipantCount, zonePeak.Timestamp));
    }

    // Peak is for the chosen day: a higher count the day after does not count
    [Fact]
    public async Task GetPeaksAsync_OnlyTheRange()
    {
        Event stored = await SaveEventAsync();
        await StoreAsync(stored, Start, 10);
        await StoreAsync(stored, Start.AddDays(1), 50);

        HistoryPeaks peaks = await _service.GetPeaksAsync(stored.Id, Start.Date, Start.Date.AddDays(1), CancellationToken.None);

        Assert.Equal(10, peaks.Event!.ParticipantCount);
    }

    [Fact]
    public async Task GetPeaksAsync_NothingStored_HasNoEventPeakAndNoZones()
    {
        Event stored = await SaveEventAsync();
        AddZone(stored, "Scene A", Rectangle(55.000, 55.005, 12.000, 12.005));

        HistoryPeaks peaks = await _service.GetPeaksAsync(stored.Id, Start, Start.AddDays(1), CancellationToken.None);

        Assert.Null(peaks.Event);
        Assert.Empty(peaks.Zones);
    }

    [Fact]
    public async Task UnknownEvent_ThrowsEventNotFoundException()
    {
        Guid unknown = Guid.NewGuid();

        await Assert.ThrowsAsync<EventNotFoundException>(() =>
            _service.GetHistoryAsync(unknown, Start, Start.AddHours(1), CancellationToken.None));
        await Assert.ThrowsAsync<EventNotFoundException>(() =>
            _service.GetPeaksAsync(unknown, Start, Start.AddHours(1), CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ToNotAfterFrom_ThrowsArgumentExceptionForTo(int hours)
    {
        Event stored = await SaveEventAsync();

        ArgumentException history = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetHistoryAsync(stored.Id, Start, Start.AddHours(hours), CancellationToken.None));
        ArgumentException peaks = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetPeaksAsync(stored.Id, Start, Start.AddHours(hours), CancellationToken.None));

        Assert.Equal("to", history.ParamName);
        Assert.Equal("to", peaks.ParamName);
    }

    private async Task<Event> SaveEventAsync(string name = "Roskilde")
    {
        Event stored = new Event(name, Start, Start.AddDays(3), 30, Rectangle(55.000, 55.010, 12.000, 12.010));
        await _events.SaveAsync(stored, CancellationToken.None);
        return stored;
    }

    private static Zone AddZone(Event target, string name, Boundary boundary)
    {
        Zone zone = new Zone(Guid.NewGuid(), name, boundary);
        target.AddZone(zone);
        return zone;
    }

    private Task StoreAsync(Event target, DateTime timestamp, int count, params (Zone Zone, int Count)[] zones) =>
        _history.SaveAsync(
            [new HistoryEntry(target.Id, timestamp, count)],
            zones.Select(zone => new ZoneHistoryEntry(zone.Zone.Id, timestamp, zone.Count)).ToList(),
            CancellationToken.None);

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
