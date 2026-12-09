using System.Net;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Every request to the Api carries the session's token (ID-19), and a 401 to a request with a
/// token signs the organizer out.
/// </summary>
public class AuthorizationMessageHandlerTests
{
    [Fact]
    public async Task WithToken_SendsItAsBearer()
    {
        RecordingHandler api = new(HttpStatusCode.OK);
        HttpClient client = Client("abc", api, new CountingNotifier());

        await client.GetAsync("http://localhost:5262/events");

        Assert.Equal("Bearer", api.LastRequest!.Headers.Authorization?.Scheme);
        Assert.Equal("abc", api.LastRequest.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task WithoutToken_SendsNoAuthorizationHeader()
    {
        RecordingHandler api = new(HttpStatusCode.OK);
        HttpClient client = Client(null, api, new CountingNotifier());

        await client.GetAsync("http://localhost:5262/events");

        Assert.Null(api.LastRequest!.Headers.Authorization);
    }

    [Fact]
    public async Task Unauthorized_WithToken_SignsOut()
    {
        CountingNotifier notifier = new();
        HttpClient client = Client("expired", new RecordingHandler(HttpStatusCode.Unauthorized), notifier);

        HttpResponseMessage response = await client.GetAsync("http://localhost:5262/events");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(1, notifier.Calls);
    }

    // A wrong password on Sign In is a 401 without a token: the page shows it, nobody is signed out
    [Fact]
    public async Task Unauthorized_WithoutToken_DoesNotSignOut()
    {
        CountingNotifier notifier = new();
        HttpClient client = Client(null, new RecordingHandler(HttpStatusCode.Unauthorized), notifier);

        await client.PostAsync("http://localhost:5262/auth/login", null);

        Assert.Equal(0, notifier.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task OtherAnswers_DoNotSignOut(HttpStatusCode status)
    {
        CountingNotifier notifier = new();
        HttpClient client = Client("abc", new RecordingHandler(status), notifier);

        await client.GetAsync("http://localhost:5262/events");

        Assert.Equal(0, notifier.Calls);
    }

    private static HttpClient Client(string? token, HttpMessageHandler api, ISessionExpirationNotifier notifier) =>
        new(new AuthorizationMessageHandler(new FixedToken(token), notifier) { InnerHandler = api });

    private sealed class FixedToken(string? token) : ITokenSource
    {
        public Task<string?> GetTokenAsync() => Task.FromResult(token);
    }

    private sealed class CountingNotifier : ISessionExpirationNotifier
    {
        public int Calls { get; private set; }

        public Task OnTokenExpiredAsync()
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
}
