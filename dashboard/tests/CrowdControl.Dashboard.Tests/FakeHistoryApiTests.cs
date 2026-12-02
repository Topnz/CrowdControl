using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// FakeHistoryApi gives the History page something to show with ?feed=fake: entries every
/// 5 minutes inside the event and the requested range, the same numbers every time, and stages
/// that go over capacity in the evening.
/// </summary>
public class FakeHistoryApiTests
{
    private readonly FakeEventsApi _events = new FakeEventsApi();
    private readonly FakeHistoryApi _history;

    public FakeHistoryApiTests()
    {
        _history = new FakeHistoryApi(_events);
    }

    [Fact]
    public async Task Entries_AreEveryFiveMinutesInsideTheRange()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime from = past.StartTime.AddHours(1);
        DateTime to = from.AddHours(2);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, from, to);

        Assert.Equal(25, history.Entries.Count);
        Assert.Equal(from, history.Entries[0].Timestamp);
        Assert.Equal(to, history.Entries[^1].Timestamp);
        Assert.All(history.Entries.Zip(history.Entries.Skip(1)),
            pair => Assert.Equal(FakeHistoryApi.Interval, pair.Second.Timestamp - pair.First.Timestamp));
    }

    // A range wider than the event only gives entries while the event ran
    [Fact]
    public async Task Entries_StayInsideTheEvent()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, past.StartTime.AddDays(-1), past.EndTime.AddDays(1));

        Assert.Equal(past.StartTime, history.Entries[0].Timestamp);
        Assert.True(history.Entries[^1].Timestamp <= past.EndTime);
    }

    [Fact]
    public async Task SameRange_GivesTheSameNumbers()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime to = past.StartTime.AddHours(3);

        EventHistoryDto first = await _history.GetHistoryAsync(past.EventId, past.StartTime, to);
        EventHistoryDto second = await new FakeHistoryApi(_events).GetHistoryAsync(past.EventId, past.StartTime, to);

        Assert.Equal(first.Entries.Select(entry => entry.ParticipantCount), second.Entries.Select(entry => entry.ParticipantCount));
    }

    // The History page must have a red row to show (ID-38)
    [Fact]
    public async Task OverFourDays_SomeStageGoesOverCapacity()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, past.StartTime, past.EndTime);

        Assert.Contains(history.Entries.SelectMany(entry => entry.Zones),
            zone => zone.Capacity is int capacity && zone.ParticipantCount > capacity);
        Assert.All(history.Entries, entry => Assert.Equal(past.Zones.Count, entry.Zones.Count));
    }

    [Fact]
    public async Task UnknownEvent_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _history.GetHistoryAsync(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), DateTime.UtcNow));
    }

    [Fact]
    public async Task UnavailableHistoryApi_SaysTheApiHasNoHistoryYet()
    {
        await Assert.ThrowsAsync<NotSupportedException>(
            () => new UnavailableHistoryApi().GetHistoryAsync(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), DateTime.UtcNow));
    }
}
