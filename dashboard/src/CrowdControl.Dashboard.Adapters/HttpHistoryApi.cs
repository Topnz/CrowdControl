using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// <see cref="IHistoryApi"/> against the real Api over HTTP (ID-37): GET /events/{eventId}/history
/// and /history/peaks with from and to as UTC in ISO 8601. 404 → <see cref="EventNotFoundException"/>,
/// 400 → <see cref="ApiValidationException"/>, anything else that is not a success →
/// <see cref="HttpRequestException"/>.
/// </summary>
public class HttpHistoryApi : IHistoryApi
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    /// <summary>Creates the client for the Api's address.</summary>
    public HttpHistoryApi(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public Task<EventHistoryDto> GetHistoryAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        GetAsync<EventHistoryDto>(eventId, "history", from, to, cancellationToken);

    /// <inheritdoc />
    public Task<HistoryPeaksDto> GetPeaksAsync(Guid eventId, DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        GetAsync<HistoryPeaksDto>(eventId, "history/peaks", from, to, cancellationToken);

    private async Task<T> GetAsync<T>(Guid eventId, string path, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        Uri uri = _api.Resolve($"/events/{eventId}/{path}?from={Iso(from)}&to={Iso(to)}");
        using HttpResponseMessage response = await _httpClient.GetAsync(uri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new EventNotFoundException(eventId);
        }
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            ValidationProblemDto? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDto>(cancellationToken);
            throw new ApiValidationException(HttpEventsApi.NormalizeKeys(problem?.Errors ?? new Dictionary<string, string[]>()));
        }
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
               ?? throw new HttpRequestException($"The Api answered {(int)response.StatusCode} without a body");
    }

    // "2026-07-01T12:00:00.0000000Z", escaped for the query string
    private static string Iso(DateTime utc) =>
        Uri.EscapeDataString(DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture));
}
