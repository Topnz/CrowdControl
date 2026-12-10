using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Receives snapshots from HeatmapBroadcaster in the Api (/hubs/heatmap), which sends one every
/// 3 seconds. See contracts/asyncapi/dashboard.yaml.
/// <para>
/// Never fails because the Api cannot be reached: <see cref="StartAsync"/> returns at once and the
/// feed keeps trying in the background every <see cref="RetryInterval"/>, also when SignalR's own
/// reconnect gives up, until it is disposed. <see cref="IsConnected"/> tells the page meanwhile.
/// </para>
/// </summary>
public class SignalRHeatmapFeed : IHeatmapFeed
{
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    private readonly ApiAddress _api;

    private readonly ITokenSource _tokenSource;
    private HubConnection? _hub;
    private CancellationTokenSource? _running;

    /// <inheritdoc />
    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    /// <summary>Creates the feed for the Api's hub; the token is sent with the connection.</summary>
    public SignalRHeatmapFeed(ApiAddress api, ITokenSource tokenSource)
    {
        _api = api;
        _tokenSource = tokenSource;
    }

    /// <inheritdoc />
    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        // Started already (e.g. the page rendered again); one connection is enough
        if (_hub is not null)
        {
            return Task.CompletedTask;
        }

        HubConnection hub = new HubConnectionBuilder()
            .WithUrl(_api.Resolve("/hubs/heatmap"), options =>
            {
                options.AccessTokenProvider = () => _tokenSource.GetTokenAsync();
            })
            .WithAutomaticReconnect()
            .Build();

        hub.On<HeatmapSnapshotDto>("HeatmapUpdated", async snapshot =>
        {
            Func<HeatmapSnapshotDto, Task>? handler = SnapshotReceived;
            if (handler != null)
            {
                await handler(snapshot);
            }
        });

        CancellationTokenSource running = new CancellationTokenSource();
        // SignalR's automatic reconnect gave up (the Api was down too long): keep trying ourselves
        hub.Closed += error =>
        {
            if (!running.IsCancellationRequested)
            {
                _ = ConnectAsync(hub, running.Token);
            }
            return Task.CompletedTask;
        };

        _hub = hub;
        _running = running;
        _ = ConnectAsync(hub, running.Token);
        return Task.CompletedTask;
    }

    // Tries until connected or disposed. A failure is expected while the Api is down, not an error.
    private static async Task ConnectAsync(HubConnection hub, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && hub.State == HubConnectionState.Disconnected)
        {
            try
            {
                await hub.StartAsync(cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                // The Api cannot be reached (yet); IsConnected stays false
            }

            try
            {
                await Task.Delay(RetryInterval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Stops the feed; <see cref="StartAsync"/> starts it again (ID-32).</summary>
    public async Task StopAsync()
    {
        // Clear the fields before awaiting, so a StartAsync that runs while this method waits
        // (the next page starting the feed) is not overwritten.
        HubConnection? hub = _hub;
        CancellationTokenSource? running = _running;
        _hub = null;
        _running = null;
        if (running != null)
        {
            await running.CancelAsync();
            running.Dispose();
        }
        if (hub != null)
        {
            await hub.DisposeAsync();
        }
    }

    /// <summary>Stops the connection.</summary>
    public async ValueTask DisposeAsync() => await StopAsync();
}
