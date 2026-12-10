using CrowdControl.Dashboard.Core.State;
using Microsoft.AspNetCore.Components;

namespace CrowdControl.Dashboard.Services;

/// <summary>Builds the address of Sign In that leads back to the current page.</summary>
public static class SignInAddress
{
    /// <summary>The Sign In address with the current page as the return URL.</summary>
    public static string For(NavigationManager navigation) =>
        ReturnUrls.SignInFor(navigation.ToBaseRelativePath(navigation.Uri));
}
