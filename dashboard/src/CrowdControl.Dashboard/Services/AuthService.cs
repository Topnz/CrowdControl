using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Signing in (ID-19): asks <see cref="IAuthApi"/> and keeps the result in
/// <see cref="SessionStore"/>. Pages use this; the HttpClient's handler only uses the store.
/// </summary>
public class AuthService
{
    private readonly IAuthApi _authApi;
    private readonly SessionStore _sessions;

    public AuthService(IAuthApi authApi, SessionStore sessions)
    {
        _authApi = authApi;
        _sessions = sessions;
    }

    /// <summary>Signs in and keeps the token; false for a wrong username or password.</summary>
    public async Task<bool> Login(string username, string password)
    {
        LoginResponseDto? response = await _authApi.SignInAsync(new LoginRequestDto { Username = username.Trim(), Password = password });
        if (response is null)
        {
            return false;
        }

        await _sessions.SaveAsync(SignInSession.From(username, response));
        return true;
    }

    public async Task<bool> IsSignedIn() => await _sessions.GetAsync() is not null;

    /// <summary>The signed-in organizer's username, or null when no one is signed in.</summary>
    public async Task<string?> GetUsernameAsync() => (await _sessions.GetAsync())?.Username;

    public Task ClearAsync() => _sessions.ClearAsync();
}
