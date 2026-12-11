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

    // As the real recorder: at the event's start + k × send interval, every moment while it runs,
    // except where the Api was down (one outage in Smukfest 2026)
    [Fact]
    public void CreateDemoData_HistoryIsStoredOncePerSendInterval_WithOneGap()
    {
        ILookup<Guid, HistoryEntry> byEvent = Data.HistoryEntries.ToLookup(entry => entry.EventId);
        int gaps = 0;

        foreach (Event seeded in Data.Events.Where(e => e.StartTime <= Now))
        {
            List<DateTime> timestamps = byEvent[seeded.Id].Select(entry => entry.Timestamp).ToList();
            TimeSpan step = TimeSpan.FromSeconds(seeded.SendInterval);

            Assert.Equal(seeded.StartTime, timestamps[0]);
            Assert.All(timestamps, timestamp => Assert.Equal(0, (timestamp - seeded.StartTime).Ticks % step.Ticks));
            gaps += timestamps.Zip(timestamps.Skip(1)).Count(pair => pair.Second - pair.First != step);
            DateTime lastPossible = (seeded.EndTime <= Now ? seeded.EndTime.AddTicks(-1) : Now);
            Assert.True(lastPossible - timestamps[^1] < step, seeded.Name);
        }

        Assert.Equal(1, gaps);
    }

    // The history is about a million rows, as a real festival with short send intervals would give
    [Fact]
    public void CreateDemoData_HistoryIsLarge()
    {
        Assert.InRange(Data.HistoryEntries.Count + Data.ZoneHistoryEntries.Count, 800_000, 2_000_000);
    }

    // Some zones stay below the 90 % warning, some reach it, some are full and some go over
    [Fact]
    public void CreateDemoData_ZonesReachEveryCapacityLevel()
    {
        Dictionary<Guid, int?> capacities = Data.Events.SelectMany(e => e.Zones).ToDictionary(z => z.Id, z => z.Capacity);
        List<double> busiest = Data.ZoneHistoryEntries
            .Where(entry => capacities[entry.ZoneId] != null)
            .GroupBy(entry => entry.ZoneId)
            .Select(zone => zone.Max(entry => entry.ParticipantCount) / (double)capacities[zone.Key]!.Value)
            .ToList();

        Assert.Contains(busiest, share => share < 0.9);
        Assert.Contains(busiest, share => share is >= 0.9 and < 1.0);
        Assert.Contains(busiest, share => share is >= 1.0 and < 1.1);
        Assert.Contains(busiest, share => share >= 1.1);
    }

    // A stage's front lies inside the stage, so it never holds more than the stage
    [Fact]
    public void CreateDemoData_AFrontNeverHoldsMoreThanItsStage()
    {
        Event site = Data.Events.Single(e => e.Name == "Smukfest 2026");
        Zone stage = site.Zones.Single(zone => zone.Name == "Bøgescenen");
        Zone front = site.Zones.Single(zone => zone.Name == "Bøgescenen – Front");
        Dictionary<DateTime, int> stageCounts = Data.ZoneHistoryEntries.Where(entry => entry.ZoneId == stage.Id)
            .ToDictionary(entry => entry.Timestamp, entry => entry.ParticipantCount);

        Assert.All(Data.ZoneHistoryEntries.Where(entry => entry.ZoneId == front.Id),
            entry => Assert.True(entry.ParticipantCount <= stageCounts[entry.Timestamp]));
    }

    // The site is busiest in the evening, the camps at night (Danish time, summer: UTC+2)
    [Fact]
    public void CreateDemoData_TheSiteIsBusiestInTheEvening_TheCampsAtNight()
    {
        int BusiestHour(string name)
        {
            Guid id = Data.Events.Single(e => e.Name == name).Id;
            HistoryEntry busiest = Data.HistoryEntries.Where(entry => entry.EventId == id).MaxBy(entry => entry.ParticipantCount)!;
            return busiest.Timestamp.AddHours(2).Hour;
        }

        Assert.Contains(BusiestHour("Smukfest 2026"), new[] { 20, 21, 22, 23, 0 });
        Assert.Contains(BusiestHour("Smukfest 2026 – Kærligheden"), new[] { 2, 3, 4, 5, 6, 7 });
    }
}
