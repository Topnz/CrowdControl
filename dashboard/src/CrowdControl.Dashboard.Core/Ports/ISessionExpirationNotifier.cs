namespace CrowdControl.Dashboard.Core.Ports;

public interface ISessionExpirationNotifier
{
    public Task OnTokenExpiredAsync();
}