using System.Net;
using System.Net.Sockets;
using CrowdControl.Simulator.Contracts;
using CrowdControl.Simulator.Simulation;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// The simulator tells "a server cannot be reached" (exit code 1) apart from a wrong answer, so
/// <see cref="CrowdControlClient"/> must answer false or null, not throw, when nothing listens.
/// </summary>
public class CrowdControlClientTests
{
    private readonly CrowdControlClient _client;

    public CrowdControlClientTests()
    {
        Uri nothingListens = new($"http://127.0.0.1:{FreePort()}/");
        _client = new CrowdControlClient(nothingListens, nothingListens);
    }

    [Fact]
    public async Task ApiIsUpAsync_NothingListens_IsFalse()
    {
        Assert.False(await _client.ApiIsUpAsync(CancellationToken.None));
    }

    [Fact]
    public async Task IngestionIsUpAsync_NothingListens_IsFalse()
    {
        Assert.False(await _client.IngestionIsUpAsync(CancellationToken.None));
    }

    // Counted as "unreachable" in the statistics, not as a wrong answer
    [Fact]
    public async Task SendPositionAsync_NothingListens_GivesNoStatus()
    {
        PositionRequestDto position = new(Guid.NewGuid(), Guid.NewGuid(), 55.86, 9.85, 8, DateTimeOffset.UtcNow);

        HttpStatusCode? status = await _client.SendPositionAsync(position, CancellationToken.None);

        Assert.Null(status);
    }

    // A cancelled run stops at once instead of being reported as an unreachable server
    [Fact]
    public async Task ApiIsUpAsync_Cancelled_Throws()
    {
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.ApiIsUpAsync(cancelled.Token));
    }

    /// <summary>A port nothing listens on: the system hands out a free one, which is closed again at once.</summary>
    private static int FreePort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
