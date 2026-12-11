using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Services;
using CrowdControl.Dashboard;
using CrowdControl.Dashboard.Core.Ports;
using CrowdControl.Dashboard.Core.State;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

ApiAddress api = ApiAddress.From(builder.Configuration["ApiBaseUrl"], new Uri(builder.HostEnvironment.BaseAddress));

// Signing in (ID-19): the session lives in sessionStorage (SessionStore), and every request to
// the Api carries its token (AuthorizationMessageHandler). The handler depends on the store, not
// on AuthService, which itself needs the HttpClient through IAuthApi.
builder.Services.AddScoped<SessionStore>();
builder.Services.AddScoped<ITokenSource>(serviceProvider => serviceProvider.GetRequiredService<SessionStore>());
builder.Services.AddScoped<ISessionExpirationNotifier, SessionExpirationNotifier>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddScoped(serviceProvider =>
{
    AuthorizationMessageHandler handler = new(
        serviceProvider.GetRequiredService<ITokenSource>(),
        serviceProvider.GetRequiredService<ISessionExpirationNotifier>())
    {
        // A DelegatingHandler must be given the handler that really sends; in WebAssembly
        // HttpClientHandler sends through the browser's fetch
        InnerHandler = new HttpClientHandler()
    };
    return new HttpClient(handler) { BaseAddress = api.BaseUrl };
});

// Where the data comes from (DataMode): ?feed=real|sim|fake in the address, remembered in the
// browser, so it survives navigating (the "offline" launch profile opens ?feed=fake, "lokal"
// ?feed=real). The environment cannot decide this: .NET 10 fixes a standalone WebAssembly app's
// environment when it is built, so the launch profile's ASPNETCORE_ENVIRONMENT never reaches the
// browser.
builder.Services.AddDataMode();
builder.Services.AddHeatmapFeed(api);
builder.Services.AddEventsApi(api);
builder.Services.AddAuthApi(api);
builder.Services.AddHistoryApi(api);
builder.Services.AddSingleton<DataModeAddress>();

builder.Services.AddScoped<MapService>();
// The sidebar's and Home's event lists (ID-24), shared so the Api is asked once
builder.Services.AddScoped<EventListService>();
// The sidebar's circles with the zones near or over capacity per running event (ID-27)
builder.Services.AddScoped<CapacityBadgeService>();

WebAssemblyHost host = builder.Build();
await ChooseDataModeAsync(host.Services);
// Pages with event data show the mode in the address (?feed=…), also after clicking around
await host.Services.GetRequiredService<DataModeAddress>().StartAsync();
await host.RunAsync();

// Runs once, before the first page: the address wins, then what the browser remembers, then Real.
// A mode in the address is remembered for the next visit.
static async Task ChooseDataModeAsync(IServiceProvider services)
{
    IJSRuntime js = services.GetRequiredService<IJSRuntime>();
    DataMode? fromAddress = DataModes.FromAddress(services.GetRequiredService<NavigationManager>().Uri);
    DataMode? remembered = null;
    try
    {
        remembered = DataModes.FromValue(await js.InvokeAsync<string?>("localStorage.getItem", DataModes.StorageKey));
        if (fromAddress is { } mode)
        {
            await js.InvokeVoidAsync("localStorage.setItem", DataModes.StorageKey, DataModes.ToValue(mode));
        }
    }
    catch (JSException)
    {
        // localStorage can be blocked (e.g. some private windows); then the mode only lasts this visit
    }
    services.GetRequiredService<CurrentDataMode>().Mode = DataModes.Choose(fromAddress, remembered);
}
