using CrowdControl.Dashboard.Core.Ports;
using Microsoft.AspNetCore.Components;

namespace CrowdControl.Dashboard.Services;

/// <summary>
/// Called when the Api answers 401 to a request that carried a token (it expired or the Api's key
/// changed): forgets the session and opens Sign In, which comes back to the same page afterwards.
/// Forgetting the session also stops the live feed (<see cref="SessionStore.Cleared"/>), as when
/// the organizer signs out (ID-32).
/// </summary>
public class SessionExpirationNotifier : ISessionExpirationNotifier
{
    private readonly NavigationManager _navigation;
    private readonly SessionStore _sessions;

    /// <summary>Creates the notifier with navigation and where the session is kept.</summary>
    public SessionExpirationNotifier(NavigationManager navigation, SessionStore sessions)
    {
        _navigation = navigation;
        _sessions = sessions;
    }

    /// <inheritdoc />
    public async Task OnTokenExpiredAsync()
    {
        await _sessions.ClearAsync();
        _navigation.NavigateTo(SignInAddress.For(_navigation));
    }
}
