using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// Java sends times with up to nine decimals, which DateTimeOffset cannot read on its own.
/// </summary>
public class IngestionTimeTests
{
    [Theory]
    [InlineData("2026-12-03T12:56:22.413632500Z")]
    [InlineData("2026-12-03T12:56:22.4136325Z")]
    public void Parse_NineOrSevenDecimals_KeepsSevenDigits(string value)
    {
        DateTimeOffset time = IngestionTime.Parse(value);

        Assert.Equal(new DateTimeOffset(2026, 12, 3, 12, 56, 22, TimeSpan.Zero).AddTicks(4136325), time);
    }

    [Theory]
    [InlineData("2026-12-03T12:56:22Z")]
    [InlineData("2026-12-03T13:56:22+01:00")]
    public void Parse_NoDecimals_ReadsTheTimeInUtc(string value)
    {
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 12, 56, 22, TimeSpan.Zero), IngestionTime.Parse(value).ToUniversalTime());
    }
}
