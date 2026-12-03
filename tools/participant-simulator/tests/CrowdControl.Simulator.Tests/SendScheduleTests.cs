using CrowdControl.Simulator.Simulation;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// A valid participant must never send closer than ingestion's rate limit allows (80 % of the
/// interval, ID-28), however long a send takes.
/// </summary>
public class SendScheduleTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    [Fact]
    public void WaitAfter_SendsStartAtLeastOneIntervalApart()
    {
        Random random = new Random(5);
        TimeSpan now = TimeSpan.Zero;
        TimeSpan? previousStart = null;

        for (int send = 0; send < 1000; send++)
        {
            if (previousStart is { } previous)
            {
                Assert.True(now - previous >= Interval * 0.8, $"Send {send} came {(now - previous).TotalSeconds} s after the previous one");
                Assert.True(now - previous >= Interval);
            }
            previousStart = now;
            // Mostly fast answers, sometimes slower than the interval (a timeout is 10 s)
            TimeSpan took = TimeSpan.FromMilliseconds(random.Next(10) == 0 ? random.Next(5_000, 15_000) : random.Next(1, 300));
            now += took + SendSchedule.WaitAfter(Interval, took);
        }
    }

    [Fact]
    public void WaitAfter_ASlowSend_IsFollowedAtOnce()
    {
        Assert.Equal(TimeSpan.Zero, SendSchedule.WaitAfter(Interval, TimeSpan.FromSeconds(12)));
        Assert.Equal(TimeSpan.FromSeconds(9.5), SendSchedule.WaitAfter(Interval, TimeSpan.FromSeconds(0.5)));
    }

    [Fact]
    public void StartDelay_SpreadsTheParticipantsEvenlyOverOneInterval()
    {
        List<TimeSpan> delays = Enumerable.Range(0, 200).Select(index => SendSchedule.StartDelay(index, 200, Interval)).ToList();

        Assert.Equal(TimeSpan.Zero, delays[0]);
        Assert.All(delays, delay => Assert.InRange(delay, TimeSpan.Zero, Interval - TimeSpan.FromTicks(1)));
        Assert.Equal(200, delays.Distinct().Count());
        Assert.Equal(TimeSpan.FromSeconds(5), delays[100]);
    }
}
