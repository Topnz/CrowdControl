using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

public class AuthService : ITokenSource
{
    private readonly IAuthApi _authApi;

    private readonly CancellationTokenSource _disposed = new CancellationTokenSource();

    private const string TokenStorageKey = "auth_token";

    private readonly IJSRuntime _js;

    public AuthService(IAuthApi authApi, IJSRuntime js)
    {
        _authApi = authApi;
        _js = js;
    }

    public async Task<bool> Login(string username, string password)
    {
        LoginRequestDto loginRequestDto = new LoginRequestDto { Username = username, Password = password };
        LoginResponseDto? loginResponse = await _authApi.SignInAsync(loginRequestDto);

        if(loginResponse == null)
            return false;

        await _js.InvokeVoidAsync("sessionStorage.setItem", TokenStorageKey, JsonSerializer.Serialize(loginResponse));
        return true;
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

        if (sessionToken.ExpiresAt <= TimeProvider.System.GetUtcNow().UtcDateTime)
            return false;

        return true;
    }

    public async Task<string?> GetTokenAsync()
    {
        string? storedData = await _js.InvokeAsync<string?>("sessionStorage.getItem", TokenStorageKey);
        LoginResponseDto? sessionToken = storedData is null
            ? null
            : JsonSerializer.Deserialize<LoginResponseDto>(storedData);
            
        if(sessionToken == null)
            return null;

        if(sessionToken.Token == null)
            return null;
        
        if (sessionToken.ExpiresAt <= TimeProvider.System.GetUtcNow().UtcDateTime)
            return null;
        
        return sessionToken.Token;
    }

    public async Task ClearAsync()
    {
        await _js.InvokeVoidAsync("sessionStorage.removeItem", TokenStorageKey);
    }
}