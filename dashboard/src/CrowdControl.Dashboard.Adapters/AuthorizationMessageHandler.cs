using System.Net;
using System.Net.Http.Headers;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Sends the signed-in organizer's token with every request to the Api
/// (<c>Authorization: Bearer …</c>, ID-19, CLAUDE.md §9.1). A 401 to a request that carried a
/// token means the token is no longer accepted, so <see cref="ISessionExpirationNotifier"/> signs
/// the organizer out. A 401 without a token (e.g. a wrong password on Sign In) is left to the caller.
/// </summary>
public class AuthorizationMessageHandler : DelegatingHandler
{
    private readonly ITokenSource _tokenSource;
    private readonly ISessionExpirationNotifier _sessionExpiration;

    /// <summary>
    /// Creates the handler with where the token comes from and who is told when it is no longer
    /// accepted.
    /// </summary>
    public AuthorizationMessageHandler(ITokenSource tokenSource, ISessionExpirationNotifier sessionExpiration)
    {
        _tokenSource = tokenSource;
        _sessionExpiration = sessionExpiration;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? token = await _tokenSource.GetTokenAsync();
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && token is not null)
        {
            await _sessionExpiration.OnTokenExpiredAsync();
        }

        return response;
    }
}
