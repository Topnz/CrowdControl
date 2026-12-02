using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>The send interval dropdown (ID-29): at least 10 seconds, 30 seconds recommended.</summary>
public class SendIntervalsTests
{
    [Fact]
    public void Options_StartAt10Seconds_AndGrow()
    {
        Assert.Equal(SendIntervals.MinimumSeconds, SendIntervals.Options[0].Seconds);
        Assert.All(SendIntervals.Options.Zip(SendIntervals.Options.Skip(1)),
            pair => Assert.True(pair.Second.Seconds > pair.First.Seconds));
    }

    [Fact]
    public void Default_Is30Seconds_AndTheOnlyOneMarkedRecommended()
    {
        SendIntervalOption recommended = Assert.Single(SendIntervals.Options, option => option.Text.Contains("(Recommended)"));
        Assert.Equal(30, recommended.Seconds);
        Assert.Equal(SendIntervals.DefaultSeconds, recommended.Seconds);
    }
}
