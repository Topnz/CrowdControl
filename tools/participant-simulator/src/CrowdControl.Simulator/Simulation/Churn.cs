namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// Phones that come and go, as at a real festival: now and then a participant stops sharing (a
/// flat battery, "Stop deling", no signal) and starts again some minutes later with a new
/// sessionId, as the mobile app does on a new consent (ID-16, ID-18). The share of phones that are
/// away swings slowly between 1 % and 7 %, so the event's total moves a little instead of
/// standing still; a phone also misses a single send now and then.
/// </summary>
public sealed class Churn
{
    /// <summary>The average share of phones that are not sharing.</summary>
    public const double MeanAway = 0.04;
    /// <summary>How far the share away swings above and below the average.</summary>
    public const double Swing = 0.03;
    /// <summary>The highest share away at any time.</summary>
    public const double MaxAway = MeanAway + Swing;
    /// <summary>The chance that a phone misses one send (one missed send keeps it counted: the window is two intervals).</summary>
    public const double MissedSendShare = 0.01;

    private static readonly TimeSpan Period = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan MinPause = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MaxPause = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan MeanPause = (MinPause + MaxPause) / 2;

    private readonly double _phase;

    /// <summary>Creates the event's churn; its swing starts at a place given by the event's ID.</summary>
    public Churn(Guid eventId)
    {
        _phase = (eventId.GetHashCode() & 0x7FFFFFFF) % 628 / 100.0;
    }

    /// <summary>The share of phones that should be away <paramref name="elapsed"/> into the run.</summary>
    public double AwayAt(TimeSpan elapsed) =>
        MeanAway + Swing * Math.Sin(2 * Math.PI * elapsed / Period + _phase);

    /// <summary>The share of phones that should be sharing then.</summary>
    public double SharingAt(TimeSpan elapsed) => 1 - AwayAt(elapsed);

    /// <summary>
    /// The chance that a sharing phone stops at this send, so as many stop as come back and the
    /// share away follows <see cref="AwayAt"/>.
    /// </summary>
    public double StopChance(TimeSpan elapsed, TimeSpan interval)
    {
        double away = AwayAt(elapsed);
        return away / (1 - away) * (interval / MeanPause);
    }

    /// <summary>How long a phone stays away.</summary>
    public TimeSpan PauseLength(Random random) => MinPause + (MaxPause - MinPause) * random.NextDouble();
}
