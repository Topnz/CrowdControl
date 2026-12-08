using System.Net;
using System.Net.Http.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

public class HttpAuthApi : IAuthApi
{
    private readonly ApiAddress _api;
    private readonly HttpClient _httpClient;

    public HttpAuthApi(ApiAddress api, HttpClient httpClient)
    {
        _api = api;
        _httpClient = httpClient;
    }

    public async Task<LoginResponseDto> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(_api.Resolve("/auth/login"), request, cancellationToken);
        return await ReadAsync<LoginResponseDto>(response, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException();
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException();
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
               ?? throw new HttpRequestException($"The Api answered {(int)response.StatusCode} without a body");
    }
}