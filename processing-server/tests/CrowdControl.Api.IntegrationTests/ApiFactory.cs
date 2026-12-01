using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// Starts the real Api in memory (TestServer) in the environment "Testing": no RabbitMQ and no
/// main-db migration (Program.cs), and the repositories are InMemory as in appsettings.json. Each
/// test creates its own factory, so the tests do not share events.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}
