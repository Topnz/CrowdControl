using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// FakeHistoryApi gives the History page something to show with ?feed=fake: one moment per send
/// interval inside the event and the requested range (from included, to not), like the Api stores
/// them (ID-37), the same numbers every time, peaks that match the moments, and stages that go over
/// capacity in the evening.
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
    public async Task Entries_AreOnePerSendIntervalInsideTheRange()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime from = past.StartTime.AddHours(1);
        DateTime to = from.AddHours(1);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, from, to);

        TimeSpan interval = TimeSpan.FromSeconds(past.SendIntervalSeconds);
        Assert.Equal((int)(TimeSpan.FromHours(1) / interval), history.Entries.Count);
        Assert.Equal(from, history.Entries[0].Timestamp);
        Assert.Equal(to - interval, history.Entries[^1].Timestamp);
        Assert.All(history.Entries.Zip(history.Entries.Skip(1)),
            pair => Assert.Equal(interval, pair.Second.Timestamp - pair.First.Timestamp));
    }

    // A range that starts between two moments begins with the next one
    [Fact]
    public async Task Entries_FromBetweenTwoMoments_StartAtTheNextMoment()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime from = past.StartTime.AddSeconds(past.SendIntervalSeconds + 1);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, from, from.AddMinutes(5));

        Assert.Equal(past.StartTime.AddSeconds(2 * past.SendIntervalSeconds), history.Entries[0].Timestamp);
    }

    // A range wider than the event only gives entries while the event ran
    [Fact]
    public async Task Entries_StayInsideTheEvent()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);

        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, past.EndTime.AddHours(-1), past.EndTime.AddDays(1));

        Assert.True(history.Entries[^1].Timestamp < past.EndTime);
        EventHistoryDto before = await _history.GetHistoryAsync(past.EventId, past.StartTime.AddDays(-1), past.StartTime);
        Assert.Empty(before.Entries);
    }

    [Fact]
    public async Task SameRange_GivesTheSameNumbers()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime to = past.StartTime.AddHours(1);

        EventHistoryDto first = await _history.GetHistoryAsync(past.EventId, past.StartTime, to);
        EventHistoryDto second = await new FakeHistoryApi(_events).GetHistoryAsync(past.EventId, past.StartTime, to);

        Assert.Equal(first.Entries.Select(entry => entry.ParticipantCount), second.Entries.Select(entry => entry.ParticipantCount));
    }

    [Fact]
    public async Task Peaks_AreTheHighestCountsOfTheMomentsInTheRange()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);
        DateTime from = past.StartTime.AddHours(6);
        DateTime to = from.AddHours(2);

        HistoryPeaksDto peaks = await _history.GetPeaksAsync(past.EventId, from, to);
        EventHistoryDto history = await _history.GetHistoryAsync(past.EventId, from, to);

        HistoryEntryDto busiest = history.Entries.First(entry => entry.ParticipantCount == history.Entries.Max(e => e.ParticipantCount));
        Assert.Equal((busiest.ParticipantCount, busiest.Timestamp), (peaks.Event!.ParticipantCount, peaks.Event.Timestamp));
        Assert.Equal(past.Zones.Select(zone => zone.ZoneId), peaks.Zones.Select(zone => zone.ZoneId));
    }

    // The History page must have a red row to show (the whole event, so the machine's time zone does not matter)
    [Fact]
    public async Task OverTheEvent_SomeStagePeaksOverCapacity()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);

        HistoryPeaksDto peaks = await _history.GetPeaksAsync(past.EventId, past.StartTime, past.EndTime);

        Assert.Contains(peaks.Zones, peak =>
            past.Zones.Single(zone => zone.ZoneId == peak.ZoneId).Capacity is int capacity && peak.ParticipantCount > capacity);
    }

    [Fact]
    public async Task Peaks_OutsideTheEvent_HaveNoEventPeak()
    {
        EventDto past = await _events.GetEventAsync(FakeEventsApi.PastSmukfestId);

        HistoryPeaksDto peaks = await _history.GetPeaksAsync(past.EventId, past.EndTime, past.EndTime.AddDays(1));

        Assert.Null(peaks.Event);
        Assert.Empty(peaks.Zones);
    }

    [Fact]
    public async Task UnknownEvent_ThrowsEventNotFound()
    {
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _history.GetHistoryAsync(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), DateTime.UtcNow));
        await Assert.ThrowsAsync<EventNotFoundException>(
            () => _history.GetPeaksAsync(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), DateTime.UtcNow));
    }
}
