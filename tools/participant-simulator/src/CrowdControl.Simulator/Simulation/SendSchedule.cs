namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// When the participants send. Ingestion lets a session through once per 80 % of the event's send
/// interval (ID-28); the simulator sends a valid participant's positions at least one whole
/// interval apart, measured from the start of one send to the start of the next, so the 20 % is
/// left for network delay as for a real phone.
/// </summary>
public static class SendSchedule
{
    /// <summary>
    /// The first send's delay for participant <paramref name="index"/> of <paramref name="count"/>:
    /// spread evenly over one interval, so the load is even and not one burst.
    /// </summary>
    public static TimeSpan StartDelay(int index, int count, TimeSpan interval) => interval * index / count;

    /// <summary>
    /// The wait after a send that took <paramref name="sendTook"/> (including an invalid position
    /// sent right after it): the rest of the interval, or nothing if the send took longer.
    /// </summary>
    public static TimeSpan WaitAfter(TimeSpan interval, TimeSpan sendTook) =>
        sendTook >= interval ? TimeSpan.Zero : interval - sendTook;
}
