using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>When the Api deletes an ended event.</summary>
/// <param name="Event">The event deleted next.</param>
/// <param name="DeletedAt">When it is deleted (UTC).</param>
public sealed record PlannedDeletion(EventDto Event, DateTime DeletedAt);

/// <summary>
/// The fixed retention rule (ID-39, CLAUDE.md §9.4), shown read-only in Settings: the Api deletes
/// an event with its zones and history 24 months after it ended. The rule itself lives in the Api;
/// this only computes what Settings shows, so keep <see cref="Months"/> equal to the Api's value.
/// </summary>
public static class DataRetention
{
    public const int Months = 24;

    /// <summary>
    /// The ended event deleted next, i.e. the one that ended first, or null when no event has ended.
    /// </summary>
    public static PlannedDeletion? Next(IEnumerable<EventDto> events, DateTime now)
    {
        EventDto? first = events
            .Where(e => e.EndTime <= now)
            .OrderBy(e => e.EndTime)
            .FirstOrDefault();
        return first is null ? null : new PlannedDeletion(first, first.EndTime.AddMonths(Months));
    }
}
