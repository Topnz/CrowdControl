using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// The real IAuthApi: POST /auth/login and POST /auth/change-password on the Api (ID-19, ID-30).
/// </summary>
public class HttpAuthApi : IAuthApi
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    /// <summary>Creates the client for the Api's address.</summary>
    public HttpAuthApi(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/auth/login"), request, cancellationToken);
        return await ReadAsync<LoginResponseDto>(response, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LoginResponseDto?> ChangePasswordAsync(ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/auth/change-password"), request, cancellationToken);

        // A wrong current password is a 400 keyed currentPassword, not a 401 (ID-30); the Api
        // spells some keys "NewPassword", so they are normalized like the events' errors
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            ValidationProblemDto? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDto>(cancellationToken);
            throw new ApiValidationException(HttpEventsApi.NormalizeKeys(problem?.Errors ?? new Dictionary<string, string[]>()));
        }

        return await ReadAsync<LoginResponseDto>(response, cancellationToken);
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return default;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
               ?? throw new HttpRequestException($"The Api answered {(int)response.StatusCode} without a body");
    }
}
