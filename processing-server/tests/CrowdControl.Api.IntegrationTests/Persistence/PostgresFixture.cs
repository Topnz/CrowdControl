using CrowdControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// A real PostgreSQL 17 (as in docker-compose.yml) in a Docker container, migrated like main-db, shared by
/// the test classes in <see cref="PostgresCollection"/>. Needs Docker running, like the Java JDBC tests.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using MainDbContext db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>A new context, configured as AddPersistence does it (Npgsql, snake_case names).</summary>
    public MainDbContext CreateContext() => new(new DbContextOptionsBuilder<MainDbContext>()
        .UseNpgsql(_container.GetConnectionString())
        .UseSnakeCaseNamingConvention()
        .Options);

    /// <summary>Empties every table; the cascades remove areas, zones and history with their events.</summary>
    public async Task ClearAsync()
    {
        await using MainDbContext db = CreateContext();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE organizers, events, history_entries, zone_history_entries CASCADE");
    }
}

/// <summary>The test classes that share one PostgreSQL container; xUnit runs them one at a time.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
