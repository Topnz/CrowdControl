using CrowdControl.Dashboard.Adapters;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The real feed must not fail when the Api is down: Active Event used to show "An unhandled
/// error has occurred" because StartAsync threw.
/// </summary>
public class SignalRHeatmapFeedTests
{
    // Port 1 on this machine: nothing listens there, so every connection is refused at once
    private static readonly ApiAddress Unreachable = ApiAddress.From("http://127.0.0.1:1", new Uri("http://localhost:5111/"));

    [Fact]
    public async Task StartAsync_ApiDown_DoesNotThrow_AndIsNotConnected()
    {
        SignalRHeatmapFeed feed = new SignalRHeatmapFeed(Unreachable, new NoToken());

        await feed.StartAsync();
        // Give the background attempt time to fail
        await Task.Delay(500);

        Assert.False(feed.IsConnected);
        await feed.DisposeAsync();
    }

    [Fact]
    public async Task StartAsync_Twice_AndAgainAfterDispose_DoesNotThrow()
    {
        SignalRHeatmapFeed feed = new SignalRHeatmapFeed(Unreachable, new NoToken());

        await feed.StartAsync();
        await feed.StartAsync();
        await feed.DisposeAsync();
        // The next Active Event starts the same feed again (MapService disposes it on leaving)
        await feed.StartAsync();
        await feed.DisposeAsync();

        Assert.False(feed.IsConnected);
    }

    // Signing out stops the feed and closes the connection (ID-32); the next sign-in starts it again
    [Fact]
    public async Task StopAsync_AndStartAgain_DoesNotThrow()
    {
        await using SignalRHeatmapFeed feed = new SignalRHeatmapFeed(Unreachable, new NoToken());

        await feed.StopAsync();
        await feed.StartAsync();
        await feed.StopAsync();
        Assert.False(feed.IsConnected);
        await feed.StartAsync();
        await feed.StopAsync();

        Assert.False(feed.IsConnected);
    }

    [Fact]
    public async Task FakeFeed_IsAlwaysConnected()
    {
        await using FakeHeatmapFeed feed = new FakeHeatmapFeed();

        Assert.True(feed.IsConnected);
    }

    private sealed class NoToken : CrowdControl.Dashboard.Core.Ports.ITokenSource
    {
        public Task<string?> GetTokenAsync() => Task.FromResult<string?>(null);
    }
}
