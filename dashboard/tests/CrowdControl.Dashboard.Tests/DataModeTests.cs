using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Tests;

/// <summary>The test modes: reading ?feed=…, and which one wins when both the address and the browser say something.</summary>
public class DataModeTests
{
    [Theory]
    [InlineData("http://localhost:5111/?feed=real", DataMode.Real)]
    [InlineData("http://localhost:5111/?feed=sim", DataMode.SimulatedPositions)]
    [InlineData("http://localhost:5111/?feed=fake", DataMode.AllFake)]
    [InlineData("http://localhost:5111/events/abc?x=1&feed=FAKE", DataMode.AllFake)]
    [InlineData("http://localhost:5111/?Feed=sim#zone-1", DataMode.SimulatedPositions)]
    [InlineData("http://localhost:5111/?feed=real&feed=sim", DataMode.SimulatedPositions)]
    public void FromAddress_ReadsTheFeedParameter(string address, DataMode expected)
    {
        Assert.Equal(expected, DataModes.FromAddress(address));
    }

    [Theory]
    [InlineData("http://localhost:5111/")]
    [InlineData("http://localhost:5111/settings")]
    [InlineData("http://localhost:5111/?feed=")]
    [InlineData("http://localhost:5111/?feed=random")]
    [InlineData("http://localhost:5111/?feeds=fake")]
    [InlineData("http://localhost:5111/#feed=fake")]
    public void FromAddress_NoKnownMode_GivesNull(string address)
    {
        Assert.Null(DataModes.FromAddress(address));
    }

    [Theory]
    [InlineData(DataMode.Real)]
    [InlineData(DataMode.SimulatedPositions)]
    [InlineData(DataMode.AllFake)]
    public void ToValue_ReadsBack(DataMode mode)
    {
        Assert.Equal(mode, DataModes.FromValue(DataModes.ToValue(mode)));
        Assert.Equal(mode, DataModes.FromAddress($"http://localhost:5111/?feed={DataModes.ToValue(mode)}"));
    }

    [Theory]
    [InlineData("http://localhost:5111/", DataMode.AllFake, "http://localhost:5111/?feed=fake")]
    [InlineData("http://localhost:5111/settings", DataMode.Real, "http://localhost:5111/settings?feed=real")]
    [InlineData("http://localhost:5111/edit-event/abc?zone=new", DataMode.SimulatedPositions, "http://localhost:5111/edit-event/abc?zone=new&feed=sim")]
    [InlineData("http://localhost:5111/?feed=real", DataMode.AllFake, "http://localhost:5111/?feed=fake")]
    [InlineData("http://localhost:5111/?Feed=sim&x=1", DataMode.Real, "http://localhost:5111/?x=1&feed=real")]
    [InlineData("http://localhost:5111/events/abc#zone-1", DataMode.AllFake, "http://localhost:5111/events/abc?feed=fake#zone-1")]
    [InlineData("http://localhost:5111/?feed=fake", DataMode.AllFake, "http://localhost:5111/?feed=fake")]
    public void WithMode_SetsTheFeedParameter(string address, DataMode mode, string expected)
    {
        Assert.Equal(expected, DataModes.WithMode(address, mode));
        Assert.Equal(mode, DataModes.FromAddress(DataModes.WithMode(address, mode)));
    }

    [Theory]
    [InlineData("events/0193a5c4-7b2e-7c1a-9f00-000000000001", true)]
    [InlineData("events/0193a5c4-7b2e-7c1a-9f00-000000000001/zones", true)]
    [InlineData("history/0193a5c4-7b2e-7c1a-9f00-000000000001?from=x", true)]
    [InlineData("edit-event/0193a5c4-7b2e-7c1a-9f00-000000000001?zone=new", true)]
    [InlineData("create-event", true)]
    [InlineData("", false)]
    [InlineData("?feed=fake", false)]
    [InlineData("settings", false)]
    [InlineData("sign-in", false)]
    [InlineData("events/not-found", false)]
    public void BelongsInAddress_OnlyOnPagesWithEventData(string relativePath, bool expected)
    {
        Assert.Equal(expected, DataModes.BelongsInAddress(relativePath));
    }

    [Theory]
    [InlineData("http://localhost:5111/?feed=fake", "?feed=fake", "http://localhost:5111/")]
    [InlineData("http://localhost:5111/settings?feed=real&x=1", "settings?feed=real&x=1", "http://localhost:5111/settings?x=1")]
    [InlineData("http://localhost:5111/settings", "settings", "http://localhost:5111/settings")]
    [InlineData("http://localhost:5111/events/abc", "events/abc", "http://localhost:5111/events/abc?feed=fake")]
    [InlineData("http://localhost:5111/history/abc?feed=real", "history/abc?feed=real", "http://localhost:5111/history/abc?feed=fake")]
    public void AddressFor_AddsTheModeOnlyWhereItMatters(string address, string relativePath, string expected)
    {
        Assert.Equal(expected, DataModes.AddressFor(address, relativePath, DataMode.AllFake));
    }

    [Fact]
    public void Choose_AddressWins_ThenRemembered_ThenReal()
    {
        Assert.Equal(DataMode.AllFake, DataModes.Choose(DataMode.AllFake, DataMode.SimulatedPositions));
        Assert.Equal(DataMode.Real, DataModes.Choose(DataMode.Real, DataMode.AllFake));
        Assert.Equal(DataMode.SimulatedPositions, DataModes.Choose(null, DataMode.SimulatedPositions));
        Assert.Equal(DataMode.Real, DataModes.Choose(null, null));
    }

    [Fact]
    public void OnlyAllFake_WorksWithoutTheApi_AndOnlyRealUsesRealPositions()
    {
        Assert.True(DataModes.UsesApi(DataMode.Real));
        Assert.True(DataModes.UsesApi(DataMode.SimulatedPositions));
        Assert.False(DataModes.UsesApi(DataMode.AllFake));

        Assert.False(DataModes.SimulatesPositions(DataMode.Real));
        Assert.True(DataModes.SimulatesPositions(DataMode.SimulatedPositions));
        Assert.True(DataModes.SimulatesPositions(DataMode.AllFake));
    }
}
