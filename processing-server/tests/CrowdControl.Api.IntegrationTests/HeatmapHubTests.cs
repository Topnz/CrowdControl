using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrowdControl.Api.Contracts;
using CrowdControl.Application;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// The live overview from end to end (ID-17, ID-26): a real SignalR client connects to /hubs/heatmap
/// on the in-memory Api and receives the HeatmapUpdated that HeatmapBroadcaster sends every 3 seconds.
/// Positions go in through IReceivePositionUseCase, as RabbitMqPositionConsumer would pass them on.
/// </summary>
public sealed class HeatmapHubTests : IAsyncDisposable
{
    private const double South = 55.670;
    private const double North = 55.680;
    private const double West = 12.560;
    private const double East = 12.580;

    // A few broadcaster ticks (3 s each), so a slow test machine does not fail the test
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(15);

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly List<HubConnection> _connections = new();

    public HeatmapHubTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (HubConnection connection in _connections)
        {
            await connection.DisposeAsync();
        }
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task RunningEventWithoutPositions_SendsNoCellsAndZeroInEveryZone()
    {
        Guid eventId = await CreateRunningEventAsync("Tom festival");
        await CreateZoneAsync(eventId, "Scene", capacity: 100);
        HubConnection connection = await ConnectAsync();

        HeatmapSnapshotDto snapshot = await NextSnapshotAsync(connection, "Tom festival", s => s.Zones.Count == 1);

        Assert.Empty(snapshot.Cells);
        ZoneCountDto zone = Assert.Single(snapshot.Zones);
        Assert.Equal(("Scene", 100, 0), (zone.Name, zone.Capacity, zone.Count));
    }

    [Fact]
    public async Task OneParticipant_IsCountedInOneCellAndInTheirZone()
    {
        Guid eventId = await CreateRunningEventAsync("En deltager");
        await CreateZoneAsync(eventId, "Scene", capacity: null);
        HubConnection connection = await ConnectAsync();

        await SendPositionAsync(eventId, Guid.NewGuid(), 55.672, 12.562);

        HeatmapSnapshotDto snapshot = await NextSnapshotAsync(connection, "En deltager", s => s.Cells.Count > 0);
        CellDto cell = Assert.Single(snapshot.Cells);
        Assert.Equal(1, cell.Count);
        Assert.Equal(1, Assert.Single(snapshot.Zones).Count);
    }

    // Counts are participants: several positions from one phone count once, several phones count each
    [Fact]
    public async Task ManyParticipants_AreCountedOnceEach()
    {
        Guid eventId = await CreateRunningEventAsync("Mange deltagere");
        await CreateZoneAsync(eventId, "Scene", capacity: null);
        HubConnection connection = await ConnectAsync();
        Guid samePhone = Guid.NewGuid();

        await SendPositionAsync(eventId, samePhone, 55.672, 12.562);
        await SendPositionAsync(eventId, samePhone, 55.673, 12.563);
        await SendPositionAsync(eventId, Guid.NewGuid(), 55.672, 12.562);
        await SendPositionAsync(eventId, Guid.NewGuid(), 55.674, 12.564);

        HeatmapSnapshotDto snapshot = await NextSnapshotAsync(connection, "Mange deltagere", s => s.Cells.Count > 0);
        Assert.Equal(3, snapshot.Cells.Sum(cell => cell.Count));
        Assert.Equal(3, Assert.Single(snapshot.Zones).Count);
    }

    [Fact]
    public async Task TwoRunningEvents_EachGetTheirOwnSnapshot()
    {
        await CreateRunningEventAsync("Festival A");
        await CreateRunningEventAsync("Festival B");
        HubConnection connection = await ConnectAsync();

        Task<HeatmapSnapshotDto> a = NextSnapshotAsync(connection, "Festival A", _ => true);
        Task<HeatmapSnapshotDto> b = NextSnapshotAsync(connection, "Festival B", _ => true);

        Assert.Equal("Festival A", (await a).EventName);
        Assert.Equal("Festival B", (await b).EventName);
    }

    // The 50 m limit (ReceivePositionService.MaxAccuracyMeters): at the limit counts, above it does not
    [Fact]
    public async Task PositionsAtAndAboveTheAccuracyLimit_OnlyTheOneAtTheLimitIsCounted()
    {
        Guid eventId = await CreateRunningEventAsync("Nøjagtighed");
        HubConnection connection = await ConnectAsync();

        await SendPositionAsync(eventId, Guid.NewGuid(), 55.672, 12.562, accuracy: 50);
        await SendPositionAsync(eventId, Guid.NewGuid(), 55.672, 12.562, accuracy: 50.1);

        HeatmapSnapshotDto snapshot = await NextSnapshotAsync(connection, "Nøjagtighed", s => s.Cells.Count > 0);
        Assert.Equal(1, snapshot.Cells.Sum(cell => cell.Count));
    }

    [Fact]
    public async Task Connect_WithoutAToken_IsRefused()
    {
        HubConnection connection = Connection(token: null);

        HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
    }

    private async Task<HubConnection> ConnectAsync()
    {
        Organizer organizer = new() { Username = "test-organizer", PasswordHash = "unused" };
        string token = _factory.Services.GetRequiredService<ITokenIssuer>().Issue(organizer).Token;
        HubConnection connection = Connection(token);
        await connection.StartAsync();
        return connection;
    }

    // Long polling, since the in-memory TestServer has no WebSockets
    private HubConnection Connection(string? token)
    {
        HubConnection connection = new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "hubs/heatmap"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                if (token is not null)
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                }
            })
            .Build();
        _connections.Add(connection);
        return connection;
    }

    /// <summary>The first snapshot for the event that matches, or a failed test after <see cref="Wait"/>.</summary>
    private static async Task<HeatmapSnapshotDto> NextSnapshotAsync(
        HubConnection connection, string eventName, Func<HeatmapSnapshotDto, bool> matches)
    {
        TaskCompletionSource<HeatmapSnapshotDto> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = connection.On<HeatmapSnapshotDto>("HeatmapUpdated", snapshot =>
        {
            if (snapshot.EventName == eventName && matches(snapshot))
            {
                received.TrySetResult(snapshot);
            }
        });
        return await received.Task.WaitAsync(Wait);
    }

    private async Task SendPositionAsync(Guid eventId, Guid sessionId, double latitude, double longitude, double accuracy = 5)
    {
        IReceivePositionUseCase useCase = _factory.Services.GetRequiredService<IReceivePositionUseCase>();
        await useCase.HandleAsync(
            new PositionReceived(sessionId, eventId, [], latitude, longitude, accuracy, DateTimeOffset.UtcNow),
            CancellationToken.None);
    }

    private async Task<Guid> CreateRunningEventAsync(string name)
    {
        DateTimeOffset start = DateTimeOffset.UtcNow.AddHours(-1);
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", new
        {
            name,
            startTime = start,
            endTime = start.AddHours(12),
            sendIntervalSeconds = 10,
            area = Rectangle(South, North, West, East)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
    }

    private async Task CreateZoneAsync(Guid eventId, string name, int? capacity)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones", new
        {
            name,
            area = Rectangle(55.671, 55.675, 12.561, 12.565),
            capacity
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static object[] Rectangle(double south, double north, double west, double east)
    {
        return
        [
            new { latitude = south, longitude = west },
            new { latitude = south, longitude = east },
            new { latitude = north, longitude = east },
            new { latitude = north, longitude = west }
        ];
    }
}
