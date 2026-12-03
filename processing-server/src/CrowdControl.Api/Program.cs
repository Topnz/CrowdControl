using CrowdControl.Api;
using CrowdControl.Api.Hubs;
using CrowdControl.Application;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Infrastructure.Messaging;
using CrowdControl.Infrastructure.Persistence;
using CrowdControl.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// User secrets are only loaded automatically in Development; Offline also needs them, so a
// hosted main-db (e.g. Neon, ConnectionStrings:MainDb) works in all three modes. Never in git.
if (builder.Environment.IsEnvironment("Offline"))
    builder.Configuration.AddUserSecrets<Program>(optional: true);

// Repositories are chosen by "Persistence:Mode" in appsettings.json: Database (main-db, default)
// or InMemory
builder.Services.AddPersistence(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddSignalR();

// The dashboard runs on its own origin (dashboard/, port 5111) and calls the Api from there.
// SignalR requires AllowCredentials and therefore explicit origins. In Development/Offline all
// origins are allowed, since LAN mode opens the dashboard via changing LAN IPs.
string[] dashboardOrigins = builder.Configuration.GetSection("Dashboard:Origins").Get<string[]>() ?? [];
bool allowAnyOrigin = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Offline");
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .SetIsOriginAllowed(origin => allowAnyOrigin || dashboardOrigins.Contains(origin))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// Disabled: the demo event is no longer used; the map only shows positions from the queue
// // Demo event as in ingestion-server's DemoEventSeeder: rectangle around Denmark,
// // split into two zones at the Great Belt
// const double denmarkSouth = 54.5;
// const double denmarkNorth = 57.8;
// const double denmarkWest = 8.0;
// const double denmarkEast = 15.2;
// const double zoneSplitLongitude = 11.0;
//
// Event demoEvent = new Event
// {
//     Name = "Demo-event",
//     // Starts an hour before now, so phones with a slightly wrong clock are not rejected
//     StartTime = DateTime.UtcNow.AddHours(-1),
//     EndTime = DateTime.UtcNow.AddDays(30),
//     SendInterval = 10,
//     Perimeter = Rectangle(denmarkSouth, denmarkNorth, denmarkWest, denmarkEast),
//     Zones = new List<Zone>
//     {
//         new Zone { Name = "Vestdanmark", Boundary = Rectangle(denmarkSouth, denmarkNorth, denmarkWest, zoneSplitLongitude) },
//         new Zone { Name = "Østdanmark", Boundary = Rectangle(denmarkSouth, denmarkNorth, zoneSplitLongitude, denmarkEast) }
//     }
// };
//
// Boundary Rectangle(double south, double north, double west, double east)
// {
//     Boundary boundary = new Boundary();
//     boundary.AddGeoPoints(new List<GeoPoint>
//     {
//         new GeoPoint { Latitude = south, Longitude = west },
//         new GeoPoint { Latitude = south, Longitude = east },
//         new GeoPoint { Latitude = north, Longitude = east },
//         new GeoPoint { Latitude = north, Longitude = west }
//     });
//     return boundary;
// }
//
// builder.Services.AddSingleton(new GridAggregator(demoEvent));
builder.Services.AddSingleton(new GridAggregator("Positioner fra køen"));
// The live overview per event (ID-26). HeatmapBroadcaster still sends the global aggregator's
// snapshot until it is switched to the monitor.
builder.Services.AddSingleton<LiveEventMonitor>();
builder.Services.AddSingleton<ILiveEventMonitor>(sp => sp.GetRequiredService<LiveEventMonitor>());
builder.Services.AddSingleton<LatestHeatmap>();
builder.Services.AddHostedService<HeatmapBroadcaster>();
builder.Services.AddSingleton<ParticipantCounter>();
builder.Services.AddScoped<RecordHistoryService>();
builder.Services.AddHostedService<HistoryRecorder>();
builder.Services.AddScoped<DeleteExpiredHistoryService>();
builder.Services.AddHostedService<ExpiredHistoryCleaner>();
builder.Services.AddSingleton<IReceivePositionUseCase, ReceivePositionService>();
builder.Services.AddScoped<EventService>();
// Offline runs without RabbitMQ, and so do the integration tests (environment "Testing",
// WebApplicationFactory), which also skip main-db below. They get fake messaging, which only
// logs the event changes that would be sent to ingestion-server (ID-23).
if (!builder.Environment.IsEnvironment("Offline") && !builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddRabbitMqMessaging(builder.Configuration);
else
    builder.Services.AddFakeMessaging();

var app = builder.Build();

// Updates main-db to the latest EF Core migration at startup (docker compose, or the hosted
// database when ConnectionStrings:MainDb points to one)
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Offline"))
{
    app.Logger.LogInformation("main-db: {Database}",
        MainDbConnectionString.Describe(MainDbConnectionString.Normalize(app.Configuration.GetConnectionString("MainDb")!)));
    using var scope = app.Services.CreateScope();
    MainDbContext db = scope.ServiceProvider.GetRequiredService<MainDbContext>();
    db.Database.Migrate();

    // Demo data in an empty main-db, so the dashboard has something to show. Only in Database
    // mode (InMemory would not see it), and never when main-db already has events.
    bool databaseMode = (app.Configuration["Persistence:Mode"] ?? "Database") == "Database";
    if (databaseMode && app.Configuration.GetValue("Seed:DemoData", false)
        && await MainDbSeeder.SeedIfEmptyAsync(db, DateTime.UtcNow, CancellationToken.None))
    {
        app.Logger.LogInformation("main-db was empty and has been seeded with demo data (Seed:DemoData)");
    }
}

app.UseCors();

app.MapControllers();
app.MapHub<HeatmapHub>("/hubs/heatmap");

StartupLinks.PrintOnStarted(app);

app.Run();

// Lets the integration tests start the Api with WebApplicationFactory<Program>
public partial class Program
{
}
