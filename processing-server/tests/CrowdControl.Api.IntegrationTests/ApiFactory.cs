using System.Net.Http.Headers;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// Starts the real Api in memory (TestServer) in the environment "Testing": no RabbitMQ and no
/// main-db migration or seeding (Program.cs). Persistence:Mode is set to InMemory here, since
/// appsettings.json defaults to Database, so the tests need neither Docker nor a hosted main-db.
/// Each test creates its own factory, so the tests do not share events.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Persistence:Mode", "InMemory");
        // Test-only key; Program.cs refuses to start without one (ID-19)
        builder.UseSetting("Jwt:SigningKey", "test-signing-key-for-integration-tests-only-0123456789");
    }

    /// <summary>A client with a valid bearer token, since every endpoint but two requires one (ID-19).</summary>
    public HttpClient CreateSignedInClient()
    {
        HttpClient client = CreateClient();
        Organizer organizer = new() { Username = "test-organizer", PasswordHash = "unused" };
        string token = Services.GetRequiredService<ITokenIssuer>().Issue(organizer).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
