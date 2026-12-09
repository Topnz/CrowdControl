using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Json.Schema;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-30 over HTTP against the real Api: POST /auth/change-password with the account the Api
/// creates from Organizer:Accounts at startup. A wrong current password is a 400, not a 401,
/// because the dashboard signs the organizer out on a 401 to a request with a token.
/// </summary>
public class ChangePasswordEndpointTests : IDisposable
{
    private const string Username = "test-organizer";
    private const string Password = "initial-test-password";
    private const string NewPassword = "a-new-test-password";

    private static readonly JsonSchema ResponseSchema = ContractSchemas.File("LoginResponse.v1.json");

    private readonly ApiFactory _apiFactory = new();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ChangePasswordEndpointTests()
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
    public async Task ChangePassword_RightCurrentPassword_Returns200WithATokenWithoutMustChangePassword()
    {
        await SignInAsync();

        HttpResponseMessage response = await ChangePasswordAsync(Password, NewPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(ResponseSchema.Evaluate(body).IsValid, body.ToString());
        Assert.False(body.GetProperty("mustChangePassword").GetBoolean());

        // The new token opens the Api
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/events")).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_RightCurrentPassword_OnlyTheNewPasswordSignsIn()
    {
        await SignInAsync();

        await ChangePasswordAsync(Password, NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(Password)).StatusCode);
        HttpResponseMessage response = await LoginAsync(NewPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns400KeyedCurrentPasswordAndKeepsThePassword()
    {
        await SignInAsync();

        HttpResponseMessage response = await ChangePasswordAsync("wrong-password", NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("currentPassword", await ErrorKeysAsync(response));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(Password)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_TooShortNewPassword_Returns400KeyedNewPasswordAndKeepsThePassword()
    {
        await SignInAsync();

        HttpResponseMessage response = await ChangePasswordAsync(Password, "123456789");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        // [MinLength] keys it "NewPassword" (the known camelCase to-do); the dashboard ignores case
        Assert.Contains("newPassword", await ErrorKeysAsync(response), StringComparer.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(Password)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_EmptyCurrentPassword_Returns400KeyedCurrentPassword()
    {
        await SignInAsync();

        HttpResponseMessage response = await ChangePasswordAsync("", NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("currentPassword", await ErrorKeysAsync(response), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChangePassword_WithoutToken_Returns401AndKeepsThePassword()
    {
        HttpResponseMessage response = await ChangePasswordAsync(Password, NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(Password)).StatusCode);
    }

    private async Task SignInAsync()
    {
        HttpResponseMessage response = await LoginAsync(Password);
        response.EnsureSuccessStatusCode();
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
    }

    private Task<HttpResponseMessage> ChangePasswordAsync(string currentPassword, string newPassword) =>
        _client.PostAsJsonAsync("/auth/change-password", new { currentPassword, newPassword });

    // A client of its own, so it carries no token
    private async Task<HttpResponseMessage> LoginAsync(string password)
    {
        using HttpClient client = _factory.CreateClient();
        return await client.PostAsJsonAsync("/auth/login", new { username = Username, password });
    }

    private static async Task<List<string>> ErrorKeysAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        return problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
    }
}
