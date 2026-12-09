using CrowdControl.Dashboard.Core.Ports;
using Microsoft.AspNetCore.Components;

namespace CrowdControl.Dashboard.Services;

public class SessionExpirationNotifier : ISessionExpirationNotifier
{
    private readonly NavigationManager navigationManager;
    private readonly AuthService authService;

    public SessionExpirationNotifier(NavigationManager navigationManager, AuthService authService)
    {
        this.navigationManager = navigationManager;
        this.authService = authService;
    }

    public async Task OnTokenExpiredAsync()
    {
        await authService.ClearAsync();
        navigationManager.NavigateTo("/sign-in");
    }
}