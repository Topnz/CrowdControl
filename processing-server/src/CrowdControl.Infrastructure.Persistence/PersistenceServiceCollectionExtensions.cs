using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Application.SignIn;
using CrowdControl.Infrastructure.Persistence.Database;
using CrowdControl.Infrastructure.Persistence.InMemory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Infrastructure.Persistence;

/// <summary>Registers main-db or the in-memory repositories (AddPersistence).</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Registers MainDbContext (used for migrations) and the repositories chosen by the setting
    /// "Persistence:Mode": "Database" (default, main-db) or "InMemory".
    /// </summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        // docker's main-db by default (appsettings.json); a hosted database such as Neon when
        // ConnectionStrings:MainDb is set in user secrets or as an environment variable
        var connectionString = MainDbConnectionString.Normalize(configuration.GetConnectionString("MainDb")
            ?? throw new InvalidOperationException("Connection string 'MainDb' is missing."));

        services.AddDbContext<MainDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        string mode = configuration["Persistence:Mode"] ?? "Database";
        switch (mode)
        {
            case "InMemory":
                AddInMemoryRepositories(services);
                break;
            case "Database":
                AddDatabaseRepositories(services);
                break;
            default:
                throw new InvalidOperationException(
                    $"Unknown Persistence:Mode '{mode}'. Use 'InMemory' or 'Database'.");
        }

        return services;
    }

    // Scoped like MainDbContext: one DbContext per request or per HistoryRecorder tick
    private static void AddDatabaseRepositories(IServiceCollection services)
    {
        services.AddScoped<IEventRepository, EfEventRepository>();
        services.AddScoped<IHistoryRepository, EfHistoryRepository>();
        services.AddScoped<IOrganizerRepository, EfOrganizerRepository>();
    }

    // Kept in memory for the lifetime of the Api, so data is lost on restart. The event repository
    // gets the same history instance, so deleting an event also deletes its history (ID-35).
    private static void AddInMemoryRepositories(IServiceCollection services)
    {
        services.AddSingleton<InMemoryHistoryRepository>();
        services.AddSingleton<IHistoryRepository>(sp => sp.GetRequiredService<InMemoryHistoryRepository>());
        services.AddSingleton<IEventRepository>(sp =>
            new InMemoryEventRepository(sp.GetRequiredService<InMemoryHistoryRepository>()));
        services.AddSingleton<IOrganizerRepository, InMemoryOrganizerRepository>();
    }
}
