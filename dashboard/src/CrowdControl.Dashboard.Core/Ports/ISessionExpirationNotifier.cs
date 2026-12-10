namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>
/// The port the Api client tells when the Api no longer accepts the session's token (401).
/// </summary>
public interface ISessionExpirationNotifier
{
    /// <summary>Forgets the session and opens Sign In.</summary>
    public Task OnTokenExpiredAsync();
}