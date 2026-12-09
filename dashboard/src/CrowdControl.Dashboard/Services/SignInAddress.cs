using CrowdControl.Dashboard.Core.State;
using Microsoft.AspNetCore.Components;

namespace CrowdControl.Dashboard.Services;

/// <summary>Builds the address of Sign In that leads back to the current page.</summary>
public static class SignInAddress
{
    public static string For(NavigationManager navigation) =>
        ReturnUrls.SignInFor(navigation.ToBaseRelativePath(navigation.Uri));
}
