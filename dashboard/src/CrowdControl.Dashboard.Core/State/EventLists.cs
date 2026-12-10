using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>
/// The sidebar's two lists (ID-24, Balsamiq "Templates"), split by the event's times at a given
/// moment (UTC):
/// <list type="bullet">
/// <item><see cref="Active"/>: running events first (the most recently started at the top), then
/// upcoming events with the next one at the top.</item>
/// <item><see cref="Past"/>: ended events, the most recently ended at the top.</item>
/// </list>
/// "Running" means start &lt;= now &lt; end, and an event has ended at its end time, the same as the
/// Api's "active" (end time in the future).
/// </summary>
public sealed class EventLists
{
    private EventLists(IReadOnlyList<EventDto> active, IReadOnlyList<EventDto> past, DateTime now)
    {
        Active = active;
        Past = past;
        Now = now;
    }

    /// <summary>Running and upcoming events, in the sidebar's order.</summary>
    public IReadOnlyList<EventDto> Active { get; }

    /// <summary>Ended events, the most recently ended first.</summary>
    public IReadOnlyList<EventDto> Past { get; }

    /// <summary>The moment the lists were split at (UTC).</summary>
    public DateTime Now { get; }

    /// <summary>
    /// Splits the events at <paramref name="now"/> into the running and upcoming events and the past
    /// ones, each in its sidebar order.
    /// </summary>
    public static EventLists Split(IEnumerable<EventDto> events, DateTime now)
    {
        List<EventDto> all = events.ToList();

        IEnumerable<EventDto> running = all
            .Where(e => IsRunning(e, now))
            .OrderByDescending(e => e.StartTime);
        IEnumerable<EventDto> upcoming = all
            .Where(e => e.StartTime > now)
            .OrderBy(e => e.StartTime);
        List<EventDto> past = all
            .Where(e => e.EndTime <= now)
            .OrderByDescending(e => e.EndTime)
            .ToList();

        return new EventLists(running.Concat(upcoming).ToList(), past, now);
    }

    /// <summary>True while the event is going on, e.g. for the live dot.</summary>
    public bool IsRunning(EventDto e) => IsRunning(e, Now);

    /// <summary>
    /// The next start or end time after <see cref="Now"/>, when the lists change (an event starts
    /// running or moves to Past Events), or null when nothing will change.
    /// </summary>
    public DateTime? NextChange()
    {
        List<DateTime> future = Active
            .SelectMany(e => new[] { e.StartTime, e.EndTime })
            .Where(time => time > Now)
            .ToList();
        return future.Count == 0 ? null : future.Min();
    }

    private static bool IsRunning(EventDto e, DateTime now) => e.StartTime <= now && now < e.EndTime;
}
