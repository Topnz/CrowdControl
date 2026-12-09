using System.Net;
using System.Text;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Signing in through the Api (<c>POST /auth/login</c>, ID-19) and the fake used with ?feed=fake.
/// </summary>
public class AuthApiTests
{
    private static readonly ApiAddress Api = ApiAddress.From("http://localhost:5262", new Uri("http://localhost:5111/"));

    private static readonly LoginRequestDto Request = new() { Username = "organizer", Password = "secret-password" };

    [Fact]
    public async Task Http_200_PostsToAuthLoginAndReturnsTheToken()
    {
        StubHandler stub = new(HttpStatusCode.OK,
            """{"token":"abc","expiresAt":"2026-12-09T14:00:00Z","mustChangePassword":true}""");

        LoginResponseDto? response = await new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request);

        Assert.Equal(HttpMethod.Post, stub.Request!.Method);
        Assert.Equal("http://localhost:5262/auth/login", stub.Request.RequestUri!.ToString());
        Assert.Contains("\"username\":\"organizer\"", stub.RequestBody);
        Assert.Equal("abc", response!.Token);
        Assert.Equal(new DateTime(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc), response.ExpiresAt.ToUniversalTime());
        Assert.True(response.MustChangePassword);
    }

    [Fact]
    public async Task Http_401_ReturnsNull()
    {
        StubHandler stub = new(HttpStatusCode.Unauthorized,
            """{"title":"Wrong username or password","status":401}""", "application/problem+json");

        Assert.Null(await new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request));
    }

    // Anything else is not a wrong password; Sign In says the Api could not be reached
    [Fact]
    public async Task Http_500_Throws()
    {
        StubHandler stub = new(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request));
    }

    [Fact]
    public async Task Fake_Organizer_SignsInWithAnyPassword()
    {
        LoginResponseDto? response = await new FakeAuthApi().SignInAsync(new LoginRequestDto { Username = "organizer", Password = "x" });

        Assert.NotNull(response);
        Assert.False(string.IsNullOrEmpty(response.Token));
        Assert.True(response.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Fake_OtherUsername_IsRejected()
    {
        Assert.Null(await new FakeAuthApi().SignInAsync(new LoginRequestDto { Username = "someone", Password = "x" }));
    }

    private sealed class StubHandler(HttpStatusCode status, string body, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string RequestBody { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            if (request.Content != null)
            {
                RequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}
