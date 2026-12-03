using CrowdControl.Application.MonitorEvent;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.ManageEvent;

/// <summary>Test fake of ILiveEventMonitor: records what the live overview was told.</summary>
internal sealed class FakeLiveEventMonitor : ILiveEventMonitor
{
    public List<Event> Changed { get; } = [];

    public List<Guid> Deleted { get; } = [];

    public void EventChanged(Event changedEvent) => Changed.Add(changedEvent);

    public void EventDeleted(Guid eventId) => Deleted.Add(eventId);
}
