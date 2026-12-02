using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The History page's table (ID-38): per zone and for the whole event the count at the chosen
/// moment (Now) and the highest count in the loaded range (Peak, Peak at); zones that went over
/// their capacity are marked.
/// </summary>
public class HistorySummaryTests
{
    private static readonly DateTime T0 = new DateTime(2026, 8, 5, 18, 0, 0, DateTimeKind.Utc);
    private static readonly Guid HallA = Guid.NewGuid();
    private static readonly Guid Lounge = Guid.NewGuid();

    private static readonly EventDto Festival = new EventDto
    {
        EventId = Guid.NewGuid(),
        Name = "Festival",
        StartTime = T0,
        EndTime = T0.AddHours(6),
        SendIntervalSeconds = 30,
        Area = [],
        Zones =
        [
            new ZoneDto { ZoneId = HallA, Name = "Hall A", Area = [] },
            new ZoneDto { ZoneId = Lounge, Name = "Lounge", Area = [] }
        ]
    };

    private static readonly List<HistoryEntryDto> Entries =
    [
        Entry(0, total: 300, hallA: 120, lounge: 22),
        Entry(5, total: 900, hallA: 468, lounge: 61),
        Entry(10, total: 900, hallA: 468, lounge: 40),
        Entry(15, total: 512, hallA: 305, lounge: 22)
    ];

    [Fact]
    public void Now_IsTheCountAtTheChosenMoment()
    {
        HistorySummary summary = HistorySummary.For(Festival, Entries, T0.AddMinutes(15));

        Assert.Equal(T0.AddMinutes(15), summary.Shown!.Timestamp);
        Assert.Equal(305, Row(summary, "Hall A").Now);
        Assert.Equal(22, Row(summary, "Lounge").Now);
        Assert.Equal(512, summary.WholeEvent.Now);
    }

    // Between two entries the page shows the last one before the moment
    [Fact]
    public void BetweenEntries_TheLastEntryBeforeTheMomentIsShown()
    {
        HistorySummary summary = HistorySummary.For(Festival, Entries, T0.AddMinutes(7));

        Assert.Equal(T0.AddMinutes(5), summary.Shown!.Timestamp);
    }

    // "Peak at" is when the peak was first reached
    [Fact]
    public void Peak_IsTheHighestCountInTheRangeAndWhenItWasFirstReached()
    {
        HistorySummary summary = HistorySummary.For(Festival, Entries, T0);

        HistoryRow hallA = Row(summary, "Hall A");
        Assert.Equal(468, hallA.Peak);
        Assert.Equal(T0.AddMinutes(5), hallA.PeakAt);
        Assert.Equal(900, summary.WholeEvent.Peak);
        Assert.Equal(T0.AddMinutes(5), summary.WholeEvent.PeakAt);
    }

    // Lounge (capacity 60) had 61 at one moment; Hall A (capacity 500) never went over
    [Fact]
    public void WentOverCapacity_IsTrueWhenTheZoneWasOverItsCapacityAtAnyMomentInTheRange()
    {
        HistorySummary summary = HistorySummary.For(Festival, Entries, T0.AddMinutes(15));

        Assert.True(Row(summary, "Lounge").WentOverCapacity);
        Assert.False(Row(summary, "Hall A").WentOverCapacity);
        Assert.Equal(ZoneLevel.Ok, Row(summary, "Lounge").Level);
        Assert.Equal(ZoneLevel.Over, Row(HistorySummary.For(Festival, Entries, T0.AddMinutes(5)), "Lounge").Level);
    }

    [Fact]
    public void NoEntries_GivesRowsWithoutCounts()
    {
        HistorySummary summary = HistorySummary.For(Festival, [], T0);

        Assert.Null(summary.Shown);
        Assert.Equal(["Hall A", "Lounge"], summary.Zones.Select(row => row.Name));
        Assert.All(summary.Zones, row => Assert.Null(row.Now));
        Assert.Null(summary.WholeEvent.PeakAt);
    }

    private static HistoryRow Row(HistorySummary summary, string name) => summary.Zones.Single(row => row.Name == name);

    private static HistoryEntryDto Entry(int minutes, int total, int hallA, int lounge)
    {
        return new HistoryEntryDto
        {
            Timestamp = T0.AddMinutes(minutes),
            ParticipantCount = total,
            Zones =
            [
                new ZoneHistoryEntryDto { ZoneId = HallA, Name = "Hall A", Capacity = 500, ParticipantCount = hallA },
                new ZoneHistoryEntryDto { ZoneId = Lounge, Name = "Lounge", Capacity = 60, ParticipantCount = lounge }
            ]
        };
    }
}
