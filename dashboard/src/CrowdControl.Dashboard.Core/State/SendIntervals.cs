namespace CrowdControl.Dashboard.Core.State;

/// <summary>One choice in the send interval dropdown.</summary>
public sealed record SendIntervalOption(int Seconds, string Text);

/// <summary>
/// The send intervals the organizer can choose from (ID-29) in the event form (EventEditor). The
/// interval is only set per event; there is no global default setting.
/// The shortest is 10 seconds: people move less than a heatmap cell (about 22 m) in that time, and
/// sending more often only costs battery, mobile network and server load. 30 seconds is
/// pre-selected in a new event and marked as recommended. The Api still accepts 1 second (sendIntervalSeconds minimum 1
/// in contracts/); raising that to 10 is a contract change for the team.
/// </summary>
public static class SendIntervals
{
    public const int MinimumSeconds = 10;
    public const int DefaultSeconds = 30;

    public static readonly IReadOnlyList<SendIntervalOption> Options =
    [
        new SendIntervalOption(10, "10 seconds"),
        new SendIntervalOption(15, "15 seconds"),
        new SendIntervalOption(DefaultSeconds, "30 seconds (Recommended)"),
        new SendIntervalOption(60, "1 minute"),
        new SendIntervalOption(120, "2 minutes"),
        new SendIntervalOption(300, "5 minutes"),
        new SendIntervalOption(600, "10 minutes")
    ];
}
