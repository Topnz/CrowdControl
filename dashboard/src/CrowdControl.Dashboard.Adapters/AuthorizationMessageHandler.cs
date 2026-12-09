
using System.Net;
using System.Net.Http.Headers;
using CrowdControl.Dashboard.Core.Ports;



namespace CrowdControl.Dashboard.Adapters;

public class AuthorizationMessageHandler : DelegatingHandler
{
    private readonly ITokenSource tokenSource;
    private readonly ISessionExpirationNotifier sessionExpirationNotifier;

    public AuthorizationMessageHandler(ITokenSource tokenSource, ISessionExpirationNotifier sessionExpirationNotifier)
    {
        this.tokenSource = tokenSource;
        this.sessionExpirationNotifier = sessionExpirationNotifier;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? token = await tokenSource.GetTokenAsync();

        if(token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",token);

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

        if(response.StatusCode == HttpStatusCode.Unauthorized && request.Headers.Authorization != null)
        {
            await sessionExpirationNotifier.OnTokenExpiredAsync();
        }
        
        return response;
    }
}