using System.Text.Json;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.JSInterop;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Keeps the <see cref="SignInSession"/> in sessionStorage, so it is gone when the tab closes
/// (decided 2026-12-08, CLAUDE.md §9.1). It is also the token source of the Api's HttpClient and
/// the SignalR feed; it does not depend on <see cref="Core.Ports.IAuthApi"/>, so the HttpClient,
/// its handler and the sign-in do not depend on each other in a circle.
/// </summary>
public sealed class SessionStore : ITokenSource
{
    private const string StorageKey = "cc-session";

    private readonly IJSRuntime _js;

    public SessionStore(IJSRuntime js)
    {
        _js = js;
    }

    /// <summary>The stored session if it is still valid, otherwise null.</summary>
    public async Task<SignInSession?> GetAsync()
    {
        string? stored;
        try
        {
            stored = await _js.InvokeAsync<string?>("sessionStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            return null;
        }

        SignInSession? session = null;
        if (stored is not null)
        {
            try
            {
                session = JsonSerializer.Deserialize<SignInSession>(stored);
            }
            catch (JsonException)
            {
                // Written by an older version: treat it as signed out
            }
        }
        return session is not null && session.IsValidAt(DateTime.UtcNow) ? session : null;
    }

    public async Task SaveAsync(SignInSession session) =>
        await _js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, JsonSerializer.Serialize(session));

    public async Task ClearAsync() =>
        await _js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);

    public async Task<string?> GetTokenAsync() => (await GetAsync())?.Token;
}
