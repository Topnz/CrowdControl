using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CrowdControl.Simulator.Contracts;

namespace CrowdControl.Simulator.Simulation;

/// <summary>
/// The simulator's calls to processing-server (create, read and delete the event) and to
/// ingestion-server (the same two calls as mobile-app/app.js). Paths and bodies follow
/// contracts/openapi/processing-api.yaml and ingestion-api.yaml.
/// </summary>
public sealed class CrowdControlClient : IDisposable
{
    private readonly HttpClient _api;
    private readonly HttpClient _ingestion;

    /// <summary>Creates the client for the Api and ingestion-server.</summary>
    public CrowdControlClient(Uri api, Uri ingestion)
    {
        _api = new HttpClient { BaseAddress = api, Timeout = TimeSpan.FromSeconds(15) };
        // Many participants send at once; a slow answer is counted as an error, not waited for.
        // Tens of thousands of phones share a pool of connections, so the machine does not run out
        // of ports; a send waits for a free connection, and its time counts towards the timeout.
        SocketsHttpHandler handler = new SocketsHttpHandler { MaxConnectionsPerServer = 1024 };
        _ingestion = new HttpClient(handler) { BaseAddress = ingestion, Timeout = TimeSpan.FromSeconds(10) };
    }

    /// <summary>True when the Api answers GET /events/active.</summary>
    public async Task<bool> ApiIsUpAsync(CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await _api.GetAsync("events/active", ct);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>
    /// Signs in with POST /auth/login (ID-19) and sends the token with every later call to the Api;
    /// the Api answers 401 to everything but GET /events/active and /auth/login without it.
    /// </summary>
    public async Task SignInAsync(string username, string password, CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.PostAsJsonAsync("auth/login", new LoginRequestDto(username, password), ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new SimulatorException($"Wrong username or password for \"{username}\". Set the password in {SimulatorOptions.PasswordVariable}, or type it when asked.");
        }
        await EnsureSuccessAsync(response, "POST /auth/login", ct);
        LoginResponseDto login = (await response.Content.ReadFromJsonAsync<LoginResponseDto>(ct))!;
        _api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
    }

    /// <summary>
    /// True when ingestion answers at all: GET /events/{eventId} for an ID no event has gives 404
    /// once it has started.
    /// </summary>
    public async Task<bool> IngestionIsUpAsync(CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await _ingestion.GetAsync($"events/{Guid.Empty}", ct);
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>POST /events: creates the festival (ID-13).</summary>
    public async Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.PostAsJsonAsync("events", request, ct);
        await EnsureSuccessAsync(response, "POST /events", ct);
        return (await response.Content.ReadFromJsonAsync<EventDto>(ct))!;
    }

    /// <summary>POST /events/{eventId}/zones: adds a stage as a zone (ID-25).</summary>
    public async Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.PostAsJsonAsync($"events/{eventId}/zones", request, ct);
        await EnsureSuccessAsync(response, $"POST /events/{eventId}/zones", ct);
        return (await response.Content.ReadFromJsonAsync<ZoneDto>(ct))!;
    }

    /// <summary>GET /events: every event with its zones, also upcoming and ended ones (ID-24).</summary>
    public async Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.GetAsync("events", ct);
        await EnsureSuccessAsync(response, "GET /events", ct);
        return (await response.Content.ReadFromJsonAsync<List<EventDto>>(ct))!;
    }

    /// <summary>The event with its area and zones, or null if the Api does not know it (404).</summary>
    public async Task<EventDto?> GetEventAsync(Guid eventId, CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.GetAsync($"events/{eventId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        await EnsureSuccessAsync(response, $"GET /events/{eventId}", ct);
        return await response.Content.ReadFromJsonAsync<EventDto>(ct);
    }

    /// <summary>DELETE /events/{eventId} (ID-35): true for 204, false if it was already gone (404).</summary>
    public async Task<bool> DeleteEventAsync(Guid eventId, CancellationToken ct)
    {
        using HttpResponseMessage response = await _api.DeleteAsync($"events/{eventId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
        await EnsureSuccessAsync(response, $"DELETE /events/{eventId}", ct);
        return true;
    }

    /// <summary>
    /// Ingestion's GET /events/{eventId}, as the mobile app asks on consent: the interval and the
    /// end time, or null while ingestion does not know the event (404). Throws when ingestion
    /// cannot be reached.
    /// </summary>
    public async Task<EventInfoDto?> GetEventInfoAsync(Guid eventId, CancellationToken ct)
    {
        using HttpResponseMessage response = await _ingestion.GetAsync($"events/{eventId}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        await EnsureSuccessAsync(response, $"ingestion GET /events/{eventId}", ct);
        return await response.Content.ReadFromJsonAsync<EventInfoDto>(ct);
    }

    /// <summary>
    /// POST /positions to ingestion, like the mobile app. Returns the status code (202, 422,
    /// 429, …), or null when ingestion could not be reached or did not answer in time.
    /// </summary>
    public async Task<HttpStatusCode?> SendPositionAsync(PositionRequestDto position, CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await _ingestion.PostAsJsonAsync("positions", position, ct);
            return response.StatusCode;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string call, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        // The Api's ProblemDetails says why, e.g. which field was rejected
        string body = await response.Content.ReadAsStringAsync(ct);
        throw new SimulatorException($"{call} gave {(int)response.StatusCode} {response.StatusCode}: {body}");
    }

    /// <summary>Closes both HTTP clients.</summary>
    public void Dispose()
    {
        _api.Dispose();
        _ingestion.Dispose();
    }
}

/// <summary>A failure the simulator reports and stops on, with a message for the user.</summary>
public class SimulatorException(string message) : Exception(message);
