using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

public class AuthService : IDisposable
{
    private readonly IAuthApi _authApi;
    private readonly NavigationManager _navigation;

    private readonly CancellationTokenSource _disposed = new CancellationTokenSource();

    private const string TokenStorageKey = "auth_token";

    //Missing services
    private readonly IJSRuntime _js;

    public AuthService(IAuthApi authApi, NavigationManager navigation, IServiceProvider services)
    {
        _authApi = authApi;
        _navigation = navigation;
        _js = services.GetRequiredService<IJSRuntime>();
    }

    public async Task Login(string username, string password)
    {
        LoginRequestDto loginRequestDto = new LoginRequestDto { Username = username, Password = password };
        LoginResponseDto loginResponse = await _authApi.SignInAsync(loginRequestDto);

        await _js.InvokeVoidAsync("sessionStorage.setItem", TokenStorageKey, JsonSerializer.Serialize(loginResponse));
    }

    public async Task<bool> IsSignedIn()
    {
        string? storedData = await _js.InvokeAsync<string?>("sessionStorage.getItem", TokenStorageKey);
        LoginResponseDto? sessionToken = storedData is null
            ? null
            : JsonSerializer.Deserialize<LoginResponseDto>(storedData);

        if (sessionToken == null)
            return false;

        if (sessionToken.Token == null)
            return false;

        if (sessionToken.ExpiresAt.CompareTo(TimeProvider.System.GetUtcNow().UtcDateTime) < 0)
            return false;

        return true;
    }

    public async Task ClearASync()
    {
        await _js.InvokeVoidAsync("sessionStorage.removeItem", TokenStorageKey);
    }

    public void Dispose()
    {
        _disposed.Cancel();
        _disposed.Dispose();
    }
}