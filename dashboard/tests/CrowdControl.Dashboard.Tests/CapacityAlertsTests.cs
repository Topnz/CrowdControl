using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The organizer is notified when a zone reaches 90 % of its capacity and when it goes over it
/// (ID-27), once per rise, not on every snapshot.
/// </summary>
public class CapacityAlertsTests
{
    private static readonly Guid HallA = Guid.NewGuid();
    private readonly CapacityAlerts _alerts = new CapacityAlerts();

    [Fact]
    public void BelowNinetyPercent_NoAlert()
    {
        Assert.Empty(_alerts.Update(Zones(449)));
    }

    [Fact]
    public void ReachingNinetyPercent_AlertsOnce()
    {
        _alerts.Update(Zones(400));

        CapacityAlert alert = Assert.Single(_alerts.Update(Zones(450)));
        Assert.Equal(ZoneLevel.Warning, alert.Level);
        Assert.Equal("Hall A has reached 90 % of its capacity (450 / 500).", alert.Text);
        Assert.Empty(_alerts.Update(Zones(470)));
    }

    [Fact]
    public void AlreadyFullOnTheFirstSnapshot_Alerts()
    {
        CapacityAlert alert = Assert.Single(_alerts.Update(Zones(480)));
        Assert.Equal(ZoneLevel.Warning, alert.Level);
    }

    [Fact]
    public void GoingOverCapacity_AlertsAgainAsOver()
    {
        _alerts.Update(Zones(460));

        CapacityAlert alert = Assert.Single(_alerts.Update(Zones(1520, capacity: 1500)));
        Assert.Equal(ZoneLevel.Over, alert.Level);
        Assert.Equal("Hall A is over capacity (1,520 / 1,500).", alert.Text);
    }

    [Fact]
    public void FallingFromOverToWarning_NoAlert()
    {
        _alerts.Update(Zones(520));

        Assert.Empty(_alerts.Update(Zones(480)));
    }

    [Fact]
    public void DroppingBelowAndRisingAgain_AlertsAgain()
    {
        _alerts.Update(Zones(460));
        _alerts.Update(Zones(300));

        Assert.Single(_alerts.Update(Zones(455)));
    }

    [Fact]
    public void ZoneWithoutCapacityOrCount_NeverAlerts()
    {
        Assert.Empty(_alerts.Update(Zones(10_000, capacity: null)));
        Assert.Empty(_alerts.Update(Zones(count: null)));
    }

    [Fact]
    public void Reset_ForgetsTheZones()
    {
        _alerts.Update(Zones(460));
        _alerts.Reset();

        Assert.Single(_alerts.Update(Zones(460)));
    }

    private static IReadOnlyList<ZoneStatus> Zones(int? count, int? capacity = 500)
    {
        EventDto e = new EventDto
        {
            EventId = Guid.NewGuid(),
            Name = "Event",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow.AddHours(1),
            SendIntervalSeconds = 10,
            Area = [],
            Zones = [new ZoneDto { ZoneId = HallA, Name = "Hall A", Area = [], Capacity = capacity }]
        };
        HeatmapSnapshotDto snapshot = new HeatmapSnapshotDto
        {
            EventName = "Event",
            Zones = count is int value ? [new ZoneCountDto { Name = "Hall A", Capacity = capacity, Count = value }] : []
        };
        return ZoneStatus.For(e, snapshot);
    }
}
