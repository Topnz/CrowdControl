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
/// <para>
/// <see cref="Cleared"/> tells what must stop when the session ends, whether the organizer
/// signed out (ID-32) or the Api no longer accepted the token (<see cref="SessionExpirationNotifier"/>).
/// It is an event so the store still depends on nothing.
/// </para>
/// </summary>
public sealed class SessionStore : ITokenSource
{
    private const string StorageKey = "cc-session";

    private readonly IJSRuntime _js;

    /// <summary>Creates the store on the browser's sessionStorage.</summary>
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

    /// <summary>Keeps the session in this tab's sessionStorage (cc-session).</summary>
    public async Task SaveAsync(SignInSession session) =>
        await _js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, JsonSerializer.Serialize(session));

    /// <summary>Raised after the session is forgotten; handlers are awaited.</summary>
    public event Func<Task>? Cleared;

    /// <summary>Forgets the session and then tells the <see cref="Cleared"/> handlers.</summary>
    public async Task ClearAsync()
    {
        await _js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);

        Func<Task>? handlers = Cleared;
        if (handlers is not null)
        {
            foreach (Func<Task> handler in handlers.GetInvocationList().Cast<Func<Task>>())
            {
                await handler();
            }
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync() => (await GetAsync())?.Token;
}
