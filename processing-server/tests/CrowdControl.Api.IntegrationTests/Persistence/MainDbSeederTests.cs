using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Seeding;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// The demo data MainDbSeeder adds to an empty main-db for the exam: Smukfest's events of
/// DemoCatalogue, 3 running, 6 upcoming and 6 ended. It is built through the domain (zones inside
/// the area, unique names), so building it at all checks the layouts; these tests check that it
/// shows what the dashboard needs and is consistent with itself.
/// </summary>
public class MainDbSeederTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 11, 9, 34, 56, DateTimeKind.Utc);

    // The exam, 18 January 2027 (Danish time)
    private static readonly DateTime Exam = new DateTime(2027, 1, 18, 23, 0, 0, DateTimeKind.Utc);

    // Many history rows: built once for all tests
    private static readonly DemoData Data = MainDbSeeder.CreateDemoData(Now);

    [Fact]
    public void CreateDemoData_Has3Running6UpcomingAnd6EndedEvents()
    {
        Assert.Equal(3, Data.Events.Count(e => e.StartTime <= Now && e.EndTime > Now));
        Assert.Equal(6, Data.Events.Count(e => e.StartTime > Now));
        Assert.Equal(6, Data.Events.Count(e => e.EndTime <= Now));
    }

    // The three areas run at once, from the day of seeding until after the exam
    [Fact]
    public void CreateDemoData_RunningEventsAreTheThreeAreas_StartTodayAndEndAfterTheExam()
    {
        List<Event> running = Data.Events.Where(e => e.StartTime <= Now && e.EndTime > Now).ToList();

        Assert.Equal(["Boldbanerne", "Kærligheden", "Smukfest"], running.Select(e => e.Name).Order());
        Assert.All(running, e =>
        {
            Assert.True(Now - e.StartTime < TimeSpan.FromDays(1), e.Name);
            Assert.True(e.EndTime > Exam, e.Name);
        });
    }

    // Upcoming ones start after the exam; ended ones ended less than 24 months before it, so the
    // Api's ID-39 job keeps them until then
    [Fact]
    public void CreateDemoData_UpcomingStartAfterTheExam_EndedSurviveTheRetentionUntilTheExam()
    {
        Assert.All(Data.Events.Where(e => e.StartTime > Now), e => Assert.True(e.StartTime > Exam, e.Name));
        Assert.All(Data.Events.Where(e => e.EndTime <= Now), e => Assert.True(e.EndTime > Exam.AddMonths(-24), e.Name));
    }

    // Every year has its three areas, and the names are unique
    [Fact]
    public void CreateDemoData_EveryYearHasTheThreeAreas()
    {
        foreach (int year in new[] { 2025, 2026, 2027, 2028 })
        {
            Assert.Contains(Data.Events, e => e.Name == $"Smukfest {year}");
            Assert.Contains(Data.Events, e => e.Name == $"Smukfest {year} – Kærligheden");
            Assert.Contains(Data.Events, e => e.Name == $"Smukfest {year} – Boldbanerne");
        }
        Assert.Equal(Data.Events.Count, Data.Events.Select(e => e.Name).Distinct().Count());
    }

    [Fact]
    public void CreateDemoData_EveryEventHasAnIdAnd5To40Zones_BothEndsUsed()
    {
        Assert.All(Data.Events, e =>
        {
            Assert.NotEqual(Guid.Empty, e.Id);
            Assert.InRange(e.Zones.Count, 5, 40);
        });
        Assert.Contains(Data.Events, e => e.Zones.Count == 5);
        Assert.Contains(Data.Events, e => e.Zones.Count == 40);
    }

    // The settings differ, so the dashboard has a wide range to show
    [Fact]
    public void CreateDemoData_SettingsVary()
    {
        List<Zone> zones = Data.Events.SelectMany(e => e.Zones).ToList();

        Assert.True(Data.Events.Select(e => e.SendInterval).Distinct().Count() >= 6);
        Assert.Contains(zones, zone => zone.Capacity == null);
        Assert.Contains(zones, zone => zone.Capacity != null);
        Assert.Contains(zones, zone => zone.Boundary.GeoPoints.Count > 4);
        Assert.All(Data.Events, e => Assert.True(e.Perimeter.GeoPoints.Count > 4, e.Name));
    }

    // A stage and its front overlap, so a participant can count in both
    [Fact]
    public void CreateDemoData_SomeZonesOverlap()
    {
        Event site = Data.Events.Single(e => e.Name == "Smukfest");
        Zone stage = site.Zones.Single(zone => zone.Name == "Bøgescenen");
        Zone front = site.Zones.Single(zone => zone.Name == "Bøgescenen – Front");

        Assert.True(stage.Boundary.Contains(front.Boundary));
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
