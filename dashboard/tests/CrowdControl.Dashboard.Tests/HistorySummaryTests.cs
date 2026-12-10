using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The History page's table (ID-37): per zone and for the whole event the count at the chosen
/// moment (Now) and the chosen day's highest count (Peak, Peak at); zones whose peak went over
/// their capacity are marked. Names and capacities come from the event, the counts from history.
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
            new ZoneDto { ZoneId = HallA, Name = "Hall A", Area = [], Capacity = 500 },
            new ZoneDto { ZoneId = Lounge, Name = "Lounge", Area = [], Capacity = 60 }
        ]
    };

    private static readonly HistoryEntryDto Moment = new HistoryEntryDto
    {
        Timestamp = T0.AddMinutes(15),
        ParticipantCount = 512,
        Zones =
        [
            // Lounge first, so the order must come from the event
            new HistoryZoneCountDto { ZoneId = Lounge, ParticipantCount = 61 },
            new HistoryZoneCountDto { ZoneId = HallA, ParticipantCount = 305 }
        ]
    };

    private static readonly HistoryPeaksDto DayPeaks = new HistoryPeaksDto
    {
        EventId = Festival.EventId,
        Event = new PeakDto { ParticipantCount = 900, Timestamp = T0.AddMinutes(5) },
        Zones =
        [
            new ZonePeakDto { ZoneId = HallA, ParticipantCount = 468, Timestamp = T0.AddMinutes(5) },
            new ZonePeakDto { ZoneId = Lounge, ParticipantCount = 61, Timestamp = T0.AddMinutes(15) }
        ]
    };

    [Fact]
    public void Now_IsTheCountAtTheChosenMomentInTheEventsZoneOrder()
    {
        HistorySummary summary = HistorySummary.For(Festival, Moment, DayPeaks);

        Assert.Same(Moment, summary.Shown);
        Assert.Equal(["Hall A", "Lounge"], summary.Zones.Select(row => row.Name));
        Assert.Equal([305, 61], summary.Zones.Select(row => row.Now));
        Assert.Equal(512, summary.WholeEvent.Now);
        Assert.Equal(HistorySummary.WholeEventName, summary.WholeEvent.Name);
    }

    [Fact]
    public void Peak_IsTheDaysPeakAndWhenItWasFirstReached()
    {
        HistorySummary summary = HistorySummary.For(Festival, Moment, DayPeaks);

        HistoryRow hallA = Row(summary, "Hall A");
        Assert.Equal((468, T0.AddMinutes(5)), (hallA.Peak, hallA.PeakAt));
        Assert.Equal((900, T0.AddMinutes(5)), (summary.WholeEvent.Peak, summary.WholeEvent.PeakAt));
    }

    // Lounge (capacity 60) peaked at 61; Hall A (capacity 500) never went over
    [Fact]
    public void WentOverCapacity_IsTrueWhenTheDaysPeakWasOverTheCapacity()
    {
        HistorySummary summary = HistorySummary.For(Festival, Moment, DayPeaks);

        Assert.True(Row(summary, "Lounge").WentOverCapacity);
        Assert.False(Row(summary, "Hall A").WentOverCapacity);
        Assert.Equal(ZoneLevel.Over, Row(summary, "Lounge").Level);
        Assert.Equal(ZoneLevel.Ok, Row(summary, "Hall A").Level);
    }

    // The Peak number's colour: Lounge peaked at 61 of 60 (over), Hall A at 468 of 500 (93.6 %, amber)
    [Fact]
    public void PeakLevel_IsTheLevelOfTheDaysPeak()
    {
        HistorySummary summary = HistorySummary.For(Festival, Moment, DayPeaks);

        Assert.Equal(ZoneLevel.Over, Row(summary, "Lounge").PeakLevel);
        Assert.Equal(ZoneLevel.Warning, Row(summary, "Hall A").PeakLevel);
        Assert.Equal(ZoneLevel.None, summary.WholeEvent.PeakLevel);
    }

    // A zone created after the moment has no count then, and none that day if it has no peak
    [Fact]
    public void ZoneWithoutCounts_HasNoNowAndNoPeak()
    {
        HistoryEntryDto onlyHallA = new HistoryEntryDto
        {
            Timestamp = T0,
            ParticipantCount = 10,
            Zones = [new HistoryZoneCountDto { ZoneId = HallA, ParticipantCount = 3 }]
        };
        HistoryPeaksDto peaksOnlyHallA = new HistoryPeaksDto
        {
            EventId = Festival.EventId,
            Event = new PeakDto { ParticipantCount = 10, Timestamp = T0 },
            Zones = [new ZonePeakDto { ZoneId = HallA, ParticipantCount = 3, Timestamp = T0 }]
        };

        HistoryRow lounge = Row(HistorySummary.For(Festival, onlyHallA, peaksOnlyHallA), "Lounge");

        Assert.Null(lounge.Now);
        Assert.Null(lounge.Peak);
        Assert.Null(lounge.PeakAt);
        Assert.False(lounge.WentOverCapacity);
    }

    [Fact]
    public void NoMomentAndNoPeaks_GivesRowsWithoutCounts()
    {
        HistorySummary summary = HistorySummary.For(Festival, null, null);

        Assert.Null(summary.Shown);
        Assert.Equal(["Hall A", "Lounge"], summary.Zones.Select(row => row.Name));
        Assert.All(summary.Zones, row => Assert.Null(row.Now));
        Assert.Null(summary.WholeEvent.Peak);
        Assert.Null(summary.WholeEvent.PeakAt);
    }

    private static HistoryRow Row(HistorySummary summary, string name) => summary.Zones.Single(row => row.Name == name);
}
