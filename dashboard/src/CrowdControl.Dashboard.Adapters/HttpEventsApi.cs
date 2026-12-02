using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IEventsApi"/> against the real Api over HTTP. Turns the answers into DTOs or
/// exceptions: 404 → <see cref="EventNotFoundException"/>, 400 → <see cref="ApiValidationException"/>
/// (with normalized keys), anything else that is not a success → <see cref="HttpRequestException"/>.
/// The JSON helpers use the web defaults (camelCase), like the Api.
/// </summary>
public class HttpEventsApi : IEventsApi
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    public HttpEventsApi(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    public async Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/events"), request, cancellationToken);
        // POST /events never answers 404, so there is no event ID to report
        return await ReadAsync<EventDto>(response, Guid.Empty, cancellationToken);
    }

    public async Task<EventDto> GetEventAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(_api.Resolve($"/events/{eventId}"), cancellationToken);
        return await ReadAsync<EventDto>(response, eventId, cancellationToken);
    }

    public async Task<ZoneDto> CreateZoneAsync(Guid eventId, CreateZoneRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve($"/events/{eventId}/zones"), request, cancellationToken);
        return await ReadAsync<ZoneDto>(response, eventId, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, Guid eventId, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new EventNotFoundException(eventId);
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
    /// so messages for the same field are merged.
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> NormalizeKeys(IReadOnlyDictionary<string, string[]> errors)
    {
        Dictionary<string, string[]> normalized = new Dictionary<string, string[]>();

        foreach (KeyValuePair<string, string[]> error in errors)
        {
            string key = string.Join(".", error.Key.Split('.').Select(LowerFirstLetter));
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
