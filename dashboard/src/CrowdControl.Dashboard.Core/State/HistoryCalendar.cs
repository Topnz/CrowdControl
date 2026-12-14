using System.Globalization;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.State;

/// <summary>A day the History page can choose (ID-37), in the browser's time zone, with its range in UTC.</summary>
/// <param name="Label">"Fri 1 Aug 2025".</param>
public sealed record HistoryDay(DateOnly Date, DateTime FromUtc, DateTime ToUtc, string Label);

/// <summary>An hour of a chosen day, with its range in UTC.</summary>
/// <param name="Label">"14:00–15:00" in the browser's time zone.</param>
public sealed record HistoryHour(DateTime FromUtc, DateTime ToUtc, string Label);

/// <summary>
/// The choices in the History page's Day and Hour dropdowns (ID-37): the days and hours the event
/// has run in, in the browser's time zone, from its start until its end or now. The ranges are
/// half-open UTC ranges for <see cref="Ports.IHistoryApi"/> (from included, to not). Hours are
/// stepped in UTC, so a day with a daylight saving change has 23 or 25 of them.
/// </summary>
public static class HistoryCalendar
{
    /// <summary>The days from the event's start to its end (or now, while it runs); none before it starts.</summary>
    public static IReadOnlyList<HistoryDay> Days(EventDto e, DateTime nowUtc, TimeZoneInfo zone)
    {
        DateTime last = LastMoment(e, nowUtc);
        if (last <= e.StartTime)
        {
            return [];
        }

        DateOnly first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(e.StartTime, zone));
        // "last" is not included, so an event ending at midnight has no day after it
        DateOnly lastDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(last.AddTicks(-1), zone));

        List<HistoryDay> days = [];
        for (DateOnly day = first; day <= lastDay; day = day.AddDays(1))
        {
            DateTime from = MidnightUtc(day, zone);
            DateTime to = MidnightUtc(day.AddDays(1), zone);
            days.Add(new HistoryDay(day, from, to, day.ToString("ddd d MMM yyyy", CultureInfo.InvariantCulture)));
        }
        return days;
    }

    /// <summary>The hours of the day in which the event ran (until now while it runs), earliest first.</summary>
    public static IReadOnlyList<HistoryHour> Hours(EventDto e, HistoryDay day, DateTime nowUtc, TimeZoneInfo zone)
    {
        DateTime last = LastMoment(e, nowUtc);
        List<HistoryHour> hours = [];
        for (DateTime from = day.FromUtc; from < day.ToUtc; from = from.AddHours(1))
        {
            DateTime to = from.AddHours(1);
            if (from < last && to > e.StartTime)
            {
                hours.Add(new HistoryHour(from, to, $"{Time(from, zone)}–{Time(to, zone)}"));
            }
        }
        return hours;
    }

    /// <summary>The hour that contains the moment, or null if none of them does.</summary>
    public static HistoryHour? HourOf(IReadOnlyList<HistoryHour> hours, DateTime utc) =>
        hours.FirstOrDefault(hour => hour.FromUtc <= utc && utc < hour.ToUtc);

    /// <summary>A moment in the Time dropdown: "14:35:30" in the browser's time zone.</summary>
    public static string TimeLabel(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone)
            .ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// What follows the time span in the History page's subtitle: nothing for an ended event,
    /// " · not started yet" before the start and " · still running, history so far" while it runs.
    /// </summary>
    public static string Status(EventDto e, DateTime nowUtc) =>
        nowUtc < e.StartTime ? " · not started yet"
        : nowUtc < e.EndTime ? " · still running, history so far"
        : "";

    // Moments are stored until the event ends, or until now while it runs
    private static DateTime LastMoment(EventDto e, DateTime nowUtc) => e.EndTime < nowUtc ? e.EndTime : nowUtc;

    private static DateTime MidnightUtc(DateOnly day, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), zone);

    private static string Time(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, zone).ToString("HH:mm", CultureInfo.InvariantCulture);
}
