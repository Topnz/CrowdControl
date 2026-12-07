using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// A zone's label on the map has the name on the first line and the count on the second, e.g.
/// "Stjernescenen" over "2000/6000", coloured by the zone's level (ID-20).
/// </summary>
public class ZoneLabelTests
{
    private static readonly Guid ZoneId = Guid.NewGuid();

    [Fact]
    public void For_WithCapacity_GivesCountSlashCapacity()
    {
        ZoneLabel label = ZoneLabel.For(ZoneId, "Stjernescenen", 2000, 6000, ZoneLevel.Ok);

        Assert.Equal(new ZoneLabel(ZoneId, "Stjernescenen", "2000/6000", "ok"), label);
    }

    [Fact]
    public void For_WithoutCapacity_GivesTheCountOnly()
    {
        ZoneLabel label = ZoneLabel.For(ZoneId, "Lounge", 38, null, ZoneLevel.None);

        Assert.Equal("38", label.Count);
        Assert.Equal("none", label.Level);
    }

    // Before the first snapshot the label is only the name, without a second line
    [Fact]
    public void For_WithoutCount_HasNoSecondLine()
    {
        ZoneLabel label = ZoneLabel.For(ZoneId, "Hall A", null, 500, ZoneLevel.None);

        Assert.Equal("Hall A", label.Name);
        Assert.Null(label.Count);
    }

    // map.js knows the levels by these names (zoneColours)
    [Theory]
    [InlineData(ZoneLevel.None, "none")]
    [InlineData(ZoneLevel.Ok, "ok")]
    [InlineData(ZoneLevel.Warning, "warning")]
    [InlineData(ZoneLevel.Over, "over")]
    public void For_GivesTheLevelInLowerCase(ZoneLevel level, string expected)
    {
        Assert.Equal(expected, ZoneLabel.For(ZoneId, "Zone", 1, 1, level).Level);
    }
}
