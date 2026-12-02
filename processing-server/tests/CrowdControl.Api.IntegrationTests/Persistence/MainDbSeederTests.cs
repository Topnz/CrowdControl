using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Seeding;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// The demo data MainDbSeeder adds to an empty main-db: the events of DemoCatalogue at real venues,
/// 5 running, 10 upcoming and 20 ended. It is built through the domain (zones inside the area,
/// unique names), so these tests mostly check that it shows what the dashboard needs and is
/// consistent with itself.
/// </summary>
public class MainDbSeederTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 1, 12, 34, 56, DateTimeKind.Utc);

    // About 100,000 history rows: built once for all tests
    private static readonly DemoData Data = MainDbSeeder.CreateDemoData(Now);

    [Fact]
    public void CreateDemoData_Has5Running10UpcomingAnd20EndedEvents()
    {
        Assert.Equal(5, Data.Events.Count(e => e.StartTime <= Now && e.EndTime > Now));
        Assert.Equal(10, Data.Events.Count(e => e.StartTime > Now));
        Assert.Equal(20, Data.Events.Count(e => e.EndTime <= Now));
    }

    // The Api's ID-39 job deletes events 24 months after they ended; seeded ones must survive it
    [Fact]
    public void CreateDemoData_EndedEventsEndedWithinTheLastYear_UpcomingOnesStartWithinAYear()
    {
        Assert.All(Data.Events.Where(e => e.EndTime <= Now), e => Assert.True(e.EndTime > Now.AddYears(-1)));
        Assert.All(Data.Events.Where(e => e.StartTime > Now), e => Assert.True(e.StartTime <= Now.AddYears(1)));
    }

    // Last year's and next year's festival have the same name with different years
    [Fact]
    public void CreateDemoData_AnnualEventsCarryTheirYear()
    {
        Assert.Contains(Data.Events, e => e.Name == "Roskilde Festival 2026" && e.EndTime <= Now);
        Assert.Contains(Data.Events, e => e.Name == "Roskilde Festival 2027" && e.StartTime > Now);
        Assert.Equal(Data.Events.Count, Data.Events.Select(e => e.Name).Distinct().Count());
    }

    [Fact]
    public void CreateDemoData_EveryEventHasAnIdAndAtLeastTwoZones()
    {
        Assert.All(Data.Events, e =>
        {
            Assert.NotEqual(Guid.Empty, e.Id);
            Assert.True(e.Zones.Count >= 2, e.Name);
        });
    }

    [Fact]
    public void CreateDemoData_HistoryOnlyForEventsThatHaveStarted_AndOnlyBetweenStartAndNow()
    {
        Dictionary<Guid, Event> events = Data.Events.ToDictionary(e => e.Id);
        HashSet<Guid> withHistory = Data.HistoryEntries.Select(entry => entry.EventId).ToHashSet();

        Assert.All(Data.Events.Where(e => e.StartTime > Now), upcoming => Assert.DoesNotContain(upcoming.Id, withHistory));
        Assert.All(Data.Events.Where(e => e.StartTime <= Now), started => Assert.Contains(started.Id, withHistory));
        Assert.All(Data.HistoryEntries, entry =>
        {
            Event owner = events[entry.EventId];
            Assert.InRange(entry.Timestamp, owner.StartTime, owner.EndTime);
            Assert.True(entry.Timestamp <= Now);
        });
    }

    [Fact]
    public void CreateDemoData_EveryZoneHasAnEntryAtEveryEventTimestamp_NeverAboveTheEventCount()
    {
        Dictionary<(Guid, DateTime), int> eventCounts = Data.HistoryEntries
            .ToDictionary(entry => (entry.EventId, entry.Timestamp), entry => entry.ParticipantCount);
        ILookup<Guid, ZoneHistoryEntry> byZone = Data.ZoneHistoryEntries.ToLookup(entry => entry.ZoneId);

        foreach (Event seeded in Data.Events.Where(e => e.StartTime <= Now))
        {
            List<DateTime> timestamps = Data.HistoryEntries.Where(entry => entry.EventId == seeded.Id)
                .Select(entry => entry.Timestamp).ToList();
            foreach (Zone zone in seeded.Zones)
            {
                Assert.Equal(timestamps, byZone[zone.Id].Select(entry => entry.Timestamp));
                Assert.All(byZone[zone.Id], entry =>
                    Assert.True(entry.ParticipantCount <= eventCounts[(seeded.Id, entry.Timestamp)]));
            }
        }
    }

    [Fact]
    public void CreateDemoData_SomeZoneReachesItsCapacity_SoTheCapacityMarkingCanBeSeen()
    {
        Dictionary<Guid, int?> capacities = Data.Events.SelectMany(e => e.Zones).ToDictionary(z => z.Id, z => z.Capacity);

        Assert.Contains(Data.ZoneHistoryEntries, entry =>
            capacities[entry.ZoneId] is int capacity && entry.ParticipantCount >= capacity);
    }

    [Fact]
    public void CreateDemoData_TimestampsAreWholeMinutes()
    {
        Assert.All(Data.HistoryEntries, entry => Assert.Equal(0, entry.Timestamp.Ticks % TimeSpan.TicksPerMinute));
    }
}
