using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Tests.Services;

/// <summary>
/// The browser's sessionStorage as SessionStore calls it through JS interop
/// (sessionStorage.getItem, setItem and removeItem), kept in a dictionary.
/// </summary>
internal sealed class FakeSessionStorage : IJSRuntime
{
    public Dictionary<string, string> Items { get; } = new Dictionary<string, string>();

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        string key = (string)args![0]!;
        switch (identifier)
        {
            case "sessionStorage.getItem":
                return ValueTask.FromResult((TValue)(object?)(Items.TryGetValue(key, out string? value) ? value : null)!);
            case "sessionStorage.setItem":
                Items[key] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            case "sessionStorage.removeItem":
                Items.Remove(key);
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new NotSupportedException(identifier);
        }
    }

    /// <summary>Stores a value directly, as an older version or another tab could have left it.</summary>
    public void Put(string key, object value) => Items[key] = value as string ?? JsonSerializer.Serialize(value);
}

/// <summary>A live feed the test drives by hand: it counts starts and stops and sends snapshots on request.</summary>
internal sealed class ManualHeatmapFeed : IHeatmapFeed
{
    public int Starts { get; private set; }
    public int Stops { get; private set; }

    public event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;

    public bool IsConnected => Starts > Stops;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        Starts++;
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        Stops++;
        return Task.CompletedTask;
    }

    public bool HasListeners => SnapshotReceived is not null;

    public Task SendAsync(HeatmapSnapshotDto snapshot) => SnapshotReceived?.Invoke(snapshot) ?? Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>An events Api whose list the test sets; it fails when <see cref="Fail"/> is set.</summary>
internal sealed class ListEventsApi : IEventsApi
{
    public List<EventDto> Events { get; set; } = [];
    public bool Fail { get; set; }
    public int Calls { get; private set; }

    public Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Fail
            ? Task.FromException<IReadOnlyList<EventDto>>(new HttpRequestException("The Api is down"))
            : Task.FromResult<IReadOnlyList<EventDto>>(Events.ToList());
    }

    public Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<ZoneDto> EditZoneAsync(Guid eventId, Guid zoneId, EditZoneRequestDto request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<EventDto> EditEventAsync(Guid eventId, EditEventRequestDto request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task DeleteEventAsync(Guid eventId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task DeleteZoneAsync(Guid eventId, Guid zoneId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

/// <summary>A NavigationManager outside the browser; NavigateTo only records the address and raises LocationChanged.</summary>
internal sealed class TestNavigationManager : NavigationManager
{
    public TestNavigationManager(string uri = "http://localhost:5111/")
    {
        Initialize("http://localhost:5111/", uri);
    }

    public string? LastNavigation { get; private set; }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
        LastNavigation = uri;
        Uri = ToAbsoluteUri(uri).ToString();
        NotifyLocationChanged(isInterceptedLink: false);
    }
}

internal static class TestEvents
{
    public static EventDto Event(string name, DateTime start, DateTime end) => new EventDto
    {
        EventId = Guid.NewGuid(),
        Name = name,
        StartTime = start,
        EndTime = end,
        SendIntervalSeconds = 30,
        Area = [],
        Zones = []
    };
}
