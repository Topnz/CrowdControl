using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Json.Schema;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-19 over HTTP against the real Api: POST /auth/login with the account the Api creates from
/// Organizer:Accounts at startup, and which endpoints need the token.
/// </summary>
public class AuthEndpointTests : IDisposable
{
    private const string Username = "test-organizer";
    private const string Password = "initial-test-password";

    private static readonly JsonSchema ResponseSchema = ContractSchemas.File("LoginResponse.v1.json");

    private readonly ApiFactory _apiFactory = new();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AuthEndpointTests()
    {
        _factory = _apiFactory.WithWebHostBuilder(builder => builder
            .UseSetting("Organizer:Accounts:0:Username", Username)
            .UseSetting("Organizer:Accounts:0:InitialPassword", Password));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _apiFactory.Dispose();
    }

    [Fact]
    public async Task Login_RightPassword_Returns200WithATokenThatOpensTheApi()
    {
        HttpResponseMessage response = await LoginAsync(Username, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(ResponseSchema.Evaluate(body).IsValid, body.ToString());
        // The account was just created from configuration, so the password must be changed (ID-31)
        Assert.True(body.GetProperty("mustChangePassword").GetBoolean());
        DateTime expiresAt = body.GetProperty("expiresAt").GetDateTime().ToUniversalTime();
        Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(110), DateTime.UtcNow.AddMinutes(121));

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/events")).StatusCode);
    }

    [Fact]
    public async Task Login_UsernameInOtherCase_Returns200()
    {
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("TEST-ORGANIZER", Password)).StatusCode);
    }

    // The same answer for a wrong password and an unknown username, so neither reveals which usernames exist
    [Theory]
    [InlineData(Username, "wrong-password")]
    [InlineData("nobody", Password)]
    public async Task Login_WrongUsernameOrPassword_Returns401ProblemDetails(string username, string password)
    {
        HttpResponseMessage response = await LoginAsync(username, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Wrong username or password", problem.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("", Password, "Username")]
    [InlineData(Username, "", "Password")]
    public async Task Login_EmptyField_Returns400NamingTheField(string username, string password, string field)
    {
        HttpResponseMessage response = await LoginAsync(username, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").EnumerateObject()
            .Any(error => string.Equals(error.Name, field, StringComparison.OrdinalIgnoreCase)), problem.ToString());
    }

    [Theory]
    [InlineData("GET", "/events")]
    [InlineData("GET", "/heatmap")]
    [InlineData("POST", "/events")]
    [InlineData("GET", "/events/01a25b98-5f3f-7b05-859a-808118a5b260")]
    [InlineData("DELETE", "/events/01a25b98-5f3f-7b05-859a-808118a5b260")]
    [InlineData("PUT", "/events/01a25b98-5f3f-7b05-859a-808118a5b260")]
    [InlineData("POST", "/events/01a25b98-5f3f-7b05-859a-808118a5b260/zones")]
    [InlineData("PUT", "/events/01a25b98-5f3f-7b05-859a-808118a5b260/zones/01a25b98-5f3f-7b05-859a-808118a5b261")]
    [InlineData("DELETE", "/events/01a25b98-5f3f-7b05-859a-808118a5b260/zones/01a25b98-5f3f-7b05-859a-808118a5b261")]
    [InlineData("GET", "/events/01a25b98-5f3f-7b05-859a-808118a5b260/history?from=2026-01-01T00:00:00Z&to=2026-01-02T00:00:00Z")]
    [InlineData("GET", "/events/01a25b98-5f3f-7b05-859a-808118a5b260/history/peaks?from=2026-01-01T00:00:00Z&to=2026-01-02T00:00:00Z")]
    [InlineData("POST", "/auth/change-password")]
    [InlineData("POST", "/hubs/heatmap/negotiate?negotiateVersion=1")]
    public async Task LockedEndpoint_WithoutAToken_Returns401(string method, string path)
    {
        using HttpRequestMessage request = new(new HttpMethod(method), path);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new { });
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task LockedEndpoint_WithATokenSignedByAnotherKey_Returns401()
    {
        HttpResponseMessage login = await LoginAsync(Username, Password);
        string token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        // Changing the signature's last characters makes it invalid
        string tampered = token[..^4] + (token.EndsWith("AAAA", StringComparison.Ordinal) ? "BBBB" : "AAAA");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/events")).StatusCode);
    }

    // Ingestion fetches the active events at startup without signing in (CLAUDE.md §1, §9.1)
    [Fact]
    public async Task ActiveEvents_WithoutAToken_Returns200()
    {
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/events/active")).StatusCode);
    }

    // The dashboard's SignalR client sends the token as access_token, since WebSockets have no headers
    [Fact]
    public async Task Hub_WithTheTokenAsAccessToken_Returns200()
    {
        HttpResponseMessage login = await LoginAsync(Username, Password);
        string token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

        HttpResponseMessage response = await _client.PostAsync(
            $"/hubs/heatmap/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<HttpResponseMessage> LoginAsync(string username, string password) =>
        _client.PostAsJsonAsync("/auth/login", new { username, password });
}
