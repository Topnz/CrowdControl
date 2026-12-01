using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Seeding;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// The demo data MainDbSeeder adds to an empty main-db. It is built through the domain, so these
/// tests mostly check that it shows what the dashboard needs and is consistent with itself.
/// </summary>
public class MainDbSeederTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 1, 12, 34, 56, DateTimeKind.Utc);
    private readonly DemoData _data = MainDbSeeder.CreateDemoData(Now);

    [Fact]
    public void CreateDemoData_HasARunningAnUpcomingAndAnEndedEvent()
    {
        Assert.Single(_data.Events, e => e.StartTime <= Now && e.EndTime > Now);
        Assert.Single(_data.Events, e => e.StartTime > Now);
        Assert.Single(_data.Events, e => e.EndTime <= Now);
    }

    [Fact]
    public void CreateDemoData_EveryEventHasAnIdAndAtLeastOneZone()
    {
        Assert.All(_data.Events, e =>
        {
            Assert.NotEqual(Guid.Empty, e.Id);
            Assert.NotEmpty(e.Zones);
        });
    }

    [Fact]
    public void CreateDemoData_HistoryOnlyForEventsThatHaveStarted_AndOnlyBetweenStartAndNow()
    {
        Event upcoming = _data.Events.Single(e => e.StartTime > Now);
        Assert.DoesNotContain(_data.HistoryEntries, entry => entry.EventId == upcoming.Id);

        Assert.All(_data.HistoryEntries, entry =>
        {
            Event owner = _data.Events.Single(e => e.Id == entry.EventId);
            Assert.InRange(entry.Timestamp, owner.StartTime, owner.EndTime);
            Assert.True(entry.Timestamp <= Now);
        });
    }

    [Fact]
    public void CreateDemoData_EveryZoneOfAStartedEventHasAnEntryAtEveryEventTimestamp_NeverAboveTheEventCount()
    {
        foreach (Event seeded in _data.Events.Where(e => e.StartTime <= Now))
        {
            List<HistoryEntry> eventEntries = _data.HistoryEntries.Where(entry => entry.EventId == seeded.Id).ToList();
            Assert.NotEmpty(eventEntries);

            foreach (Zone zone in seeded.Zones)
            {
                List<ZoneHistoryEntry> zoneEntries = _data.ZoneHistoryEntries.Where(entry => entry.ZoneId == zone.Id).ToList();
                Assert.Equal(eventEntries.Select(entry => entry.Timestamp), zoneEntries.Select(entry => entry.Timestamp));
                Assert.All(zoneEntries, zoneEntry => Assert.True(zoneEntry.ParticipantCount <=
                    eventEntries.Single(entry => entry.Timestamp == zoneEntry.Timestamp).ParticipantCount));
            }
        }
    }

    [Fact]
    public void CreateDemoData_SomeZoneReachesItsCapacity_SoTheCapacityMarkingCanBeSeen()
    {
        Dictionary<Guid, int?> capacities = _data.Events.SelectMany(e => e.Zones).ToDictionary(z => z.Id, z => z.Capacity);

        Assert.Contains(_data.ZoneHistoryEntries, entry =>
            capacities[entry.ZoneId] is int capacity && entry.ParticipantCount >= capacity);
    }

    [Fact]
    public void CreateDemoData_TimestampsAreWholeMinutes()
    {
        Assert.All(_data.HistoryEntries, entry => Assert.Equal(0, entry.Timestamp.Ticks % TimeSpan.TicksPerMinute));
    }
}
