using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>Settings' "Next automatic deletion" (ID-39): the event that ended first, 24 months after its end.</summary>
public class DataRetentionTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Next_IsTheEventThatEndedFirst_24MonthsAfterItsEnd()
    {
        EventDto[] events =
        [
            Event("Friday Bar Week 42", Now.AddDays(-7)),
            Event("Company Dating Spring 2025", new DateTime(2025, 3, 14, 22, 0, 0, DateTimeKind.Utc)),
            Event("Study Start 2025", new DateTime(2025, 9, 1, 20, 0, 0, DateTimeKind.Utc))
        ];

        PlannedDeletion? next = DataRetention.Next(events, Now);

        Assert.NotNull(next);
        Assert.Equal("Company Dating Spring 2025", next.Event.Name);
        Assert.Equal(new DateTime(2027, 3, 14, 22, 0, 0, DateTimeKind.Utc), next.DeletedAt);
    }

    // Upcoming and running events are not deleted, however early they started
    [Fact]
    public void Next_IgnoresEventsThatHaveNotEnded()
    {
        PlannedDeletion? next = DataRetention.Next([Event("Smukfest", Now.AddDays(3))], Now);

        Assert.Null(next);
    }

    [Fact]
    public void Next_NoEvents_IsNull()
    {
        Assert.Null(DataRetention.Next([], Now));
    }

    // An event that ends exactly now has ended, so its deletion is planned
    [Fact]
    public void Next_EventEndingExactlyNow_IsPlanned24MonthsFromNow()
    {
        PlannedDeletion? next = DataRetention.Next([Event("Smukfest", Now)], Now);

        Assert.NotNull(next);
        Assert.Equal(Now.AddMonths(24), next.DeletedAt);
    }

    private static EventDto Event(string name, DateTime end) => new EventDto
    {
        EventId = Guid.NewGuid(),
        Name = name,
        StartTime = end.AddHours(-6),
        EndTime = end,
        SendIntervalSeconds = 30,
        Area = [],
        Zones = []
    };
}
