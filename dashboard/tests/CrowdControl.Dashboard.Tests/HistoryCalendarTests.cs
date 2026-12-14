using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The History page's Day and Hour dropdowns (ID-37): the days and hours the event ran in, in the
/// browser's time zone, until its end or now, as half-open UTC ranges. Danish time is used here
/// (UTC+2 in summer), built by hand so the tests do not depend on the machine's time zone.
/// </summary>
public class HistoryCalendarTests
{
    private static readonly TimeZoneInfo Danish = TimeZoneInfo.CreateCustomTimeZone(
        "Test/Danish", TimeSpan.FromHours(1), "Danish", "Danish",
        "Danish summer", [TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date, DateTime.MaxValue.Date, TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 5, DayOfWeek.Sunday))]);

    // Wednesday 1 July 2026 22:30 to Friday 3 July 01:15 Danish time (UTC+2)
    private static readonly EventDto Festival = Event(
        new DateTime(2026, 7, 1, 20, 30, 0, DateTimeKind.Utc),
        new DateTime(2026, 7, 2, 23, 15, 0, DateTimeKind.Utc));

    private static readonly DateTime LongAfter = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Days_AreTheLocalDaysTheEventRanIn()
    {
        IReadOnlyList<HistoryDay> days = HistoryCalendar.Days(Festival, LongAfter, Danish);

        Assert.Equal(["Wed 1 Jul 2026", "Thu 2 Jul 2026", "Fri 3 Jul 2026"], days.Select(day => day.Label));
        // Danish midnight is 22:00 UTC the evening before
        Assert.Equal(new DateTime(2026, 6, 30, 22, 0, 0, DateTimeKind.Utc), days[0].FromUtc);
        Assert.Equal(new DateTime(2026, 7, 1, 22, 0, 0, DateTimeKind.Utc), days[0].ToUtc);
    }

    [Fact]
    public void Status_SaysWhetherTheEventHasStartedOrStillRuns()
    {
        Assert.Equal(" · not started yet", HistoryCalendar.Status(Festival, Festival.StartTime.AddMinutes(-1)));
        Assert.Equal(" · still running, history so far", HistoryCalendar.Status(Festival, Festival.StartTime));
        Assert.Equal(" · still running, history so far", HistoryCalendar.Status(Festival, Festival.EndTime.AddTicks(-1)));
        Assert.Equal("", HistoryCalendar.Status(Festival, Festival.EndTime));
        Assert.Equal("", HistoryCalendar.Status(Festival, LongAfter));
    }

    [Fact]
    public void Days_WhileTheEventRuns_StopAtNow()
    {
        IReadOnlyList<HistoryDay> days = HistoryCalendar.Days(Festival, new DateTime(2026, 7, 1, 23, 0, 0, DateTimeKind.Utc), Danish);

        // 01:00 Danish time on Thursday
        Assert.Equal(["Wed 1 Jul 2026", "Thu 2 Jul 2026"], days.Select(day => day.Label));
    }

    [Fact]
    public void Days_BeforeTheEventStarts_AreNone()
    {
        Assert.Empty(HistoryCalendar.Days(Festival, Festival.StartTime.AddMinutes(-1), Danish));
    }

    // An event that ends at midnight has no moments on the next day
    [Fact]
    public void Days_EventEndingAtMidnight_HasNoDayAfterIt()
    {
        EventDto e = Event(new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 22, 0, 0, DateTimeKind.Utc));

        Assert.Equal(["Wed 1 Jul 2026"], HistoryCalendar.Days(e, LongAfter, Danish).Select(day => day.Label));
    }

    [Fact]
    public void Hours_OnTheFirstDay_StartWithTheHourTheEventStartedIn()
    {
        HistoryDay first = HistoryCalendar.Days(Festival, LongAfter, Danish)[0];

        IReadOnlyList<HistoryHour> hours = HistoryCalendar.Hours(Festival, first, LongAfter, Danish);

        Assert.Equal(["22:00–23:00", "23:00–00:00"], hours.Select(hour => hour.Label));
        Assert.Equal(new DateTime(2026, 7, 1, 20, 0, 0, DateTimeKind.Utc), hours[0].FromUtc);
        Assert.Equal(new DateTime(2026, 7, 1, 21, 0, 0, DateTimeKind.Utc), hours[0].ToUtc);
    }

    [Fact]
    public void Hours_OnAWholeDay_AreAll24AndOnTheLastDayEndWithTheEnd()
    {
        IReadOnlyList<HistoryDay> days = HistoryCalendar.Days(Festival, LongAfter, Danish);

        Assert.Equal(24, HistoryCalendar.Hours(Festival, days[1], LongAfter, Danish).Count);
        Assert.Equal(["00:00–01:00", "01:00–02:00"], HistoryCalendar.Hours(Festival, days[2], LongAfter, Danish).Select(hour => hour.Label));
    }

    // The last Sunday in October has 25 hours in Denmark
    [Fact]
    public void Hours_OnTheDayWinterTimeStarts_Are25()
    {
        EventDto autumn = Event(new DateTime(2026, 10, 20, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 30, 0, 0, 0, DateTimeKind.Utc));
        HistoryDay day = HistoryCalendar.Days(autumn, LongAfter, Danish).Single(candidate => candidate.Label == "Sun 25 Oct 2026");

        Assert.Equal(25, HistoryCalendar.Hours(autumn, day, LongAfter, Danish).Count);
    }

    [Fact]
    public void HourOf_FindsTheHourThatContainsTheMoment()
    {
        HistoryDay first = HistoryCalendar.Days(Festival, LongAfter, Danish)[0];
        IReadOnlyList<HistoryHour> hours = HistoryCalendar.Hours(Festival, first, LongAfter, Danish);

        Assert.Equal("23:00–00:00", HistoryCalendar.HourOf(hours, new DateTime(2026, 7, 1, 21, 59, 30, DateTimeKind.Utc))!.Label);
        Assert.Null(HistoryCalendar.HourOf(hours, new DateTime(2026, 7, 1, 22, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void TimeLabel_IsLocalWithSeconds()
    {
        Assert.Equal("22:35:30", HistoryCalendar.TimeLabel(new DateTime(2026, 7, 1, 20, 35, 30, DateTimeKind.Utc), Danish));
    }

    private static EventDto Event(DateTime start, DateTime end) => new EventDto
    {
        EventId = Guid.NewGuid(),
        Name = "Festival",
        StartTime = start,
        EndTime = end,
        SendIntervalSeconds = 30,
        Area = [],
        Zones = []
    };
}
