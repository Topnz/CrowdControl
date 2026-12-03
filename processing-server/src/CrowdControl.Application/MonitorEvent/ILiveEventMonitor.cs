using CrowdControl.Domain;

namespace CrowdControl.Application.MonitorEvent;

/// <summary>
/// Tells the live overview about changes to events and zones as soon as they are saved, so a new
/// zone is counted in the next snapshot without a restart (ID-26). Called by EventService.
/// </summary>
public interface ILiveEventMonitor
{
    /// <summary>An event was created or changed, or one of its zones was added or deleted.</summary>
    void EventChanged(Event changedEvent);

    /// <summary>An event was deleted (ID-35); its positions are forgotten.</summary>
    void EventDeleted(Guid eventId);
}
