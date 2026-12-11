using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IEventsApi"/> against the real Api over HTTP. Turns the answers into DTOs or
/// exceptions: 404 on a call about one event → <see cref="EventNotFoundException"/> (or
/// <see cref="ZoneNotFoundException"/> when the title says the zone is missing), 400 → <see cref="ApiValidationException"/>
/// (with normalized keys), anything else that is not a success → <see cref="HttpRequestException"/>.
/// The JSON helpers use the web defaults (camelCase), like the Api.
/// </summary>
public class HttpEventsApi : IEventsApi
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    /// <summary>Creates the client for the Api's address.</summary>
    public HttpEventsApi(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        // No 404 or 400 here: the list is empty when there are no events
        List<EventDto>? events = await _httpClient.GetFromJsonAsync<List<EventDto>>(_api.Resolve("/events"), cancellationToken);
        return events ?? [];
    }

    /// <inheritdoc />
    public async Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/events"), request, cancellationToken);
        // POST /events names no event, so a 404 (e.g. a wrong ApiBaseUrl) is a plain HttpRequestException
        return await ReadAsync<EventDto>(response, null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(_api.Resolve($"/events/{eventId}"), cancellationToken);
        return await ReadAsync<EventDto>(response, eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve($"/events/{eventId}/zones"), request, cancellationToken);
        return await ReadAsync<ZoneDto>(response, eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ZoneDto> EditZoneAsync(Guid eventId, Guid zoneId, EditZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PutAsJsonAsync(_api.Resolve($"/events/{eventId}/zones/{zoneId}"), request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            await ThrowNotFoundAsync(response, eventId, zoneId, cancellationToken);
        }
        return await ReadAsync<ZoneDto>(response, eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EventDto> EditEventAsync(Guid eventId, EditEventRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PutAsJsonAsync(_api.Resolve($"/events/{eventId}"), request, cancellationToken);
        return await ReadAsync<EventDto>(response, eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.DeleteAsync(_api.Resolve($"/events/{eventId}"), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new EventNotFoundException(eventId);
        }

        // 204 without a body
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc />
    public async Task DeleteZoneAsync(Guid eventId, Guid zoneId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.DeleteAsync(_api.Resolve($"/events/{eventId}/zones/{zoneId}"), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            await ThrowNotFoundAsync(response, eventId, zoneId, cancellationToken);
        }

        // 204 without a body
        response.EnsureSuccessStatusCode();
    }

    // Both 404s are ProblemDetails; only the title tells a deleted zone from a deleted event.
    // Without a readable title (e.g. a wrong ApiBaseUrl) it is treated as the event.
    private static async Task ThrowNotFoundAsync(HttpResponseMessage response, Guid eventId, Guid zoneId, CancellationToken cancellationToken)
    {
        ValidationProblemDto? problem = await ReadProblemAsync(response, cancellationToken);
        if (problem?.Title == ZoneNotFoundTitle)
        {
            throw new ZoneNotFoundException(eventId, zoneId);
        }
        throw new EventNotFoundException(eventId);
    }

    /// <summary>The title of the Api's 404 for a missing zone (EventsController.ZoneNotFound).</summary>
    public const string ZoneNotFoundTitle = "Zone not found";

    private static async Task<ValidationProblemDto?> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ValidationProblemDto>(cancellationToken);
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    // eventId is the event the request is about; without one, a 404 is not "event not found"
    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, Guid? eventId, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.NotFound && eventId is Guid notFoundId)
        {
            throw new EventNotFoundException(notFoundId);
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            ValidationProblemDto? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDto>(cancellationToken);
            throw new ApiValidationException(NormalizeKeys(problem?.Errors ?? new Dictionary<string, string[]>()));
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
               ?? throw new HttpRequestException($"The Api answered {(int)response.StatusCode} without a body");
    }

    /// <summary>
    /// "Name" → "name", "Area[1].Latitude" → "area[1].latitude": a lower-case first letter in every
    /// part, like the JSON. The Api mixes both spellings today (open question in CLAUDE.md §9.2),
    /// so messages for the same field are merged. JSON binding errors use a JSON path
    /// ("$.startTime"), so a leading "$." is removed and they get the same key as the field.
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> NormalizeKeys(IReadOnlyDictionary<string, string[]> errors)
    {
        Dictionary<string, string[]> normalized = new Dictionary<string, string[]>();

        foreach (KeyValuePair<string, string[]> error in errors)
        {
            string path = error.Key.StartsWith("$.", StringComparison.Ordinal) ? error.Key[2..] : error.Key;
            string key = string.Join(".", path.Split('.').Select(LowerFirstLetter));
            normalized[key] = normalized.TryGetValue(key, out string[]? existing)
                ? [.. existing, .. error.Value]
                : error.Value;
        }

        return normalized;
    }

    private static string LowerFirstLetter(string part)
    {
        return part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..];
    }
}
