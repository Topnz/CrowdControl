using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The sidebar's lists (ID-24): Active Events has running events first, then upcoming events
/// with the next one at the top; Past Events has the most recently ended first. An event moves
/// to Past Events at its end time.
/// </summary>
public class EventListsTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Split_PutsRunningFirstThenUpcomingWithTheNextOneAtTheTop()
    {
        EventDto runningLong = Event("Running since yesterday", Now.AddDays(-1), Now.AddDays(1));
        EventDto runningShort = Event("Running since an hour", Now.AddHours(-1), Now.AddHours(1));
        EventDto nextWeek = Event("Next week", Now.AddDays(7), Now.AddDays(8));
        EventDto tomorrow = Event("Tomorrow", Now.AddDays(1), Now.AddDays(2));

        EventLists lists = EventLists.Split([nextWeek, runningLong, tomorrow, runningShort], Now);

        Assert.Equal(["Running since an hour", "Running since yesterday", "Tomorrow", "Next week"], Names(lists.Active));
        Assert.Empty(lists.Past);
    }

    [Fact]
    public void Split_PutsEndedEventsInPastWithTheMostRecentlyEndedFirst()
    {
        EventDto lastYear = Event("Last year", Now.AddYears(-1), Now.AddYears(-1).AddHours(6));
        EventDto lastWeek = Event("Last week", Now.AddDays(-7), Now.AddDays(-7).AddHours(6));
        EventDto running = Event("Running", Now.AddHours(-1), Now.AddHours(1));

        EventLists lists = EventLists.Split([lastYear, running, lastWeek], Now);

        Assert.Equal(["Last week", "Last year"], Names(lists.Past));
        Assert.Equal(["Running"], Names(lists.Active));
    }

    // Like the Api: an event has ended at its end time, and is running from its start time
    [Fact]
    public void Split_AtTheEndTime_TheEventIsPast_AndAtTheStartTime_ItIsRunning()
    {
        EventDto endsNow = Event("Ends now", Now.AddHours(-2), Now);
        EventDto startsNow = Event("Starts now", Now, Now.AddHours(2));

        EventLists lists = EventLists.Split([endsNow, startsNow], Now);

        Assert.Equal(["Ends now"], Names(lists.Past));
        EventDto active = Assert.Single(lists.Active);
        Assert.True(lists.IsRunning(active));
    }

    [Fact]
    public void IsRunning_IsFalseForAnUpcomingEvent()
    {
        EventDto upcoming = Event("Tomorrow", Now.AddDays(1), Now.AddDays(2));

        EventLists lists = EventLists.Split([upcoming], Now);

        Assert.False(lists.IsRunning(upcoming));
    }

    // The sidebar waits until then and splits again, so the running event moves without a reload
    [Fact]
    public void NextChange_IsTheEarliestStartOrEndTimeAfterNow()
    {
        EventDto running = Event("Running", Now.AddHours(-1), Now.AddHours(3));
        EventDto upcoming = Event("Upcoming", Now.AddHours(2), Now.AddHours(5));
        EventDto ended = Event("Ended", Now.AddDays(-2), Now.AddDays(-1));

        EventLists lists = EventLists.Split([running, upcoming, ended], Now);

        Assert.Equal(Now.AddHours(2), lists.NextChange());
    }

    [Fact]
    public void NextChange_IsNullWhenOnlyEndedEventsAreLeft()
    {
        EventLists lists = EventLists.Split([Event("Ended", Now.AddDays(-2), Now.AddDays(-1))], Now);

        Assert.Null(lists.NextChange());
    }

    [Fact]
    public void Split_NoEvents_GivesTwoEmptyLists()
    {
        EventLists lists = EventLists.Split([], Now);

        Assert.Empty(lists.Active);
        Assert.Empty(lists.Past);
        Assert.Null(lists.NextChange());
    }

    private static string[] Names(IReadOnlyList<EventDto> events) => events.Select(e => e.Name).ToArray();

    private static EventDto Event(string name, DateTime start, DateTime end)
    {
        return new EventDto
        {
            EventId = Guid.NewGuid(),
            Name = name,
            StartTime = start,
            EndTime = end,
            SendIntervalSeconds = 10,
            Area = [],
            Zones = []
        };
    }
}
