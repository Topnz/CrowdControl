namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>The port the Api clients get the signed-in organizer's token from.</summary>
public interface ITokenSource
{
    /// <summary>The token, or null when no one is signed in or the session has expired.</summary>
    Task<string?> GetTokenAsync();
}