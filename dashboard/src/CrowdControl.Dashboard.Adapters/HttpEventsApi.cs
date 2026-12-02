using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IEventsApi"/> against the real Api over HTTP. Turns the answers into DTOs or
/// exceptions: 404 on a call about one event → <see cref="EventNotFoundException"/>, 400 → <see cref="ApiValidationException"/>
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

    public async Task<IReadOnlyList<EventDto>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        // No 404 or 400 here: the list is empty when there are no events
        List<EventDto>? events = await _httpClient.GetFromJsonAsync<List<EventDto>>(_api.Resolve("/events"), cancellationToken);
        return events ?? [];
    }

    public async Task<EventDto> CreateEventAsync(CreateEventRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/events"), request, cancellationToken);
        // POST /events names no event, so a 404 (e.g. a wrong ApiBaseUrl) is a plain HttpRequestException
        return await ReadAsync<EventDto>(response, null, cancellationToken);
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

    public async Task<EventDto> EditEventAsync(Guid eventId, EditEventRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PutAsJsonAsync(_api.Resolve($"/events/{eventId}"), request, cancellationToken);
        return await ReadAsync<EventDto>(response, eventId, cancellationToken);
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
