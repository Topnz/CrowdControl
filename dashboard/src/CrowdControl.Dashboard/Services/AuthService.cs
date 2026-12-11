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

    /// <summary>Creates the service with the Api client and where the session is kept.</summary>
    public AuthService(IAuthApi authApi, SessionStore sessions)
    {
        _authApi = authApi;
        _sessions = sessions;
    }

    /// <summary>
    /// Raised after signing in and after the password is changed, so the sidebar can show or
    /// hide the reminder to change the password (ID-31).
    /// </summary>
    public event Action? SessionChanged;

    /// <summary>Signs in and keeps the token; false for a wrong username or password.</summary>
    public async Task<bool> Login(string username, string password)
    {
        LoginResponseDto? response = await _authApi.SignInAsync(new LoginRequestDto { Username = username.Trim(), Password = password });
        if (response is null)
        {
            return false;
        }

        await _sessions.SaveAsync(SignInSession.From(username, response));
        SessionChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Changes the signed-in organizer's password (ID-30) and keeps the new token, whose
    /// MustChangePassword is false (ID-31). False if no one is signed in or the session is no
    /// longer accepted (the Api client then opens Sign In). Throws
    /// <see cref="ApiValidationException"/> for a wrong current password or a broken rule.
    /// </summary>
    public async Task<bool> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        SignInSession? session = await _sessions.GetAsync();
        if (session is null)
        {
            return false;
        }

        LoginResponseDto? response = await _authApi.ChangePasswordAsync(
            new ChangePasswordRequestDto { CurrentPassword = currentPassword, NewPassword = newPassword });
        if (response is null)
        {
            return false;
        }

        await _sessions.SaveAsync(SignInSession.From(session.Username, response));
        SessionChanged?.Invoke();
        return true;
    }

    /// <summary>True if a session that has not expired is kept.</summary>
    public async Task<bool> IsSignedIn() => await _sessions.GetAsync() is not null;

    /// <summary>
    /// True while the signed-in organizer still has the password they were given (ID-31); nothing
    /// is locked meanwhile (decided 2026-12-10), the sidebar and Settings only remind them.
    /// </summary>
    public async Task<bool> MustChangePasswordAsync() => (await _sessions.GetAsync())?.MustChangePassword ?? false;

    /// <summary>The signed-in organizer's username, or null when no one is signed in.</summary>
    public async Task<string?> GetUsernameAsync() => (await _sessions.GetAsync())?.Username;

    /// <summary>
    /// Signs out (ID-32): forgets the token in this browser, which also stops the live feed
    /// (<see cref="SessionStore.Cleared"/>). The Api is not called: the token is a JWT that the
    /// Api does not keep, so there is nothing to end there; a copy taken earlier stays valid
    /// until it expires.
    /// </summary>
    public Task SignOutAsync() => _sessions.ClearAsync();
}
