using CrowdControl.Api;
using CrowdControl.Api.Auth;
using CrowdControl.Api.Hubs;
using CrowdControl.Application;
using CrowdControl.Application.ManageEvent;
using CrowdControl.Application.MonitorEvent;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Application.SignIn;
using CrowdControl.Application.ViewHistory;
using CrowdControl.Infrastructure.Messaging;
using CrowdControl.Infrastructure.Persistence;
using CrowdControl.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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

// The live overview: one snapshot per running event, sent by HeatmapBroadcaster (ID-17, ID-26)
builder.Services.AddSingleton<LiveEventMonitor>();
builder.Services.AddSingleton<ILiveEventMonitor>(sp => sp.GetRequiredService<LiveEventMonitor>());
builder.Services.AddScoped<LiveOverviewService>();
builder.Services.AddSingleton<LatestHeatmap>();
builder.Services.AddHostedService<HeatmapBroadcaster>();
// History (ID-37): the live counts stored once per send interval, and read by the History page
builder.Services.AddSingleton<HistorySlots>();
builder.Services.AddScoped<RecordHistoryService>();
builder.Services.AddHostedService<HistoryRecorder>();
builder.Services.AddScoped<HistoryService>();
builder.Services.AddScoped<DeleteExpiredHistoryService>();
builder.Services.AddHostedService<ExpiredHistoryCleaner>();
builder.Services.AddSingleton<IReceivePositionUseCase, ReceivePositionService>();
builder.Services.AddScoped<EventService>();
// Sign-in (ID-19): Jwt:Issuer, Jwt:Audience and Jwt:LifetimeMinutes come from appsettings.json,
// Jwt:SigningKey only from user secrets or the environment. The token issuer and the password
// hasher hold no per-request state, so one instance of each serves every request; SignInService and
// ChangePasswordService (ID-30) are scoped because they use the scoped organizer repository.
builder.Services.AddOptions<JwtOptions>().Bind(builder.Configuration.GetSection(JwtOptions.Section));
builder.Services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
builder.Services.AddScoped<SignInService>();
builder.Services.AddScoped<ChangePasswordService>();
builder.Services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
builder.Services.AddScoped<OrganizerAccountSeeder>();
// Token validation (ID-19): same issuer, audience and key as JwtTokenIssuer; the key is checked at startup
JwtOptions jwtOptions = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>()
                        ?? throw new InvalidOperationException("The Jwt section is missing");
SecurityKey signingKey = jwtOptions.CreateSigningKey();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = signingKey,
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = JwtRegisteredClaimNames.Sub
    };
    // WebSockets cannot send headers, so the hub gets the token as ?access_token=
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            string accessToken = context.Request.Query["access_token"].ToString();
            if (!String.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
    options.MapInboundClaims = false;
});
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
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

    // The exam's demo data in an empty main-db. Off by default: turn it on for one start with
    // Seed:DemoData = true (e.g. the environment variable Seed__DemoData=true). Only in Database
    // mode (InMemory would not see it), and never when main-db already has events.
    bool databaseMode = (app.Configuration["Persistence:Mode"] ?? "Database") == "Database";
    if (databaseMode && app.Configuration.GetValue("Seed:DemoData", false)
        && await MainDbSeeder.SeedIfEmptyAsync(db, DateTime.UtcNow, app.Logger, CancellationToken.None))
    {
        app.Logger.LogInformation("main-db was empty and has been seeded with demo data (Seed:DemoData)");
    }
}

// Organizer accounts from configuration (Organizer:Accounts in user secrets). Outside the block
// above, so it also runs in InMemory mode and in the integration tests; after it, so the
// organizers table exists.
await OrganizerAccountStartup.CreateMissingAccountsAsync(app, CancellationToken.None);

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<HeatmapHub>("/hubs/heatmap");

StartupLinks.PrintOnStarted(app);

app.Run();

// Lets the integration tests start the Api with WebApplicationFactory<Program>
/// <summary>
/// The Api's entry point; public and partial so the integration tests can start it with
/// WebApplicationFactory.
/// </summary>
public partial class Program
{
}
