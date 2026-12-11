using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrowdControl.Application.RecordHistory;
using CrowdControl.Domain;
using Json.Schema;
using Microsoft.Extensions.DependencyInjection;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-37 over HTTP against the real Api (routing, controller, HistoryService and the in-memory
/// repositories): GET /events/{eventId}/history and /history/peaks, with the answers checked
/// against contracts/schemas/rest/EventHistory.v1.json and HistoryPeaks.v1.json.
/// </summary>
public class HistoryEndpointTests : IDisposable
{
    private const double South = 55.670;
    private const double North = 55.680;
    private const double West = 12.560;
    private const double East = 12.580;

    // Tomorrow, so the event is upcoming and the Api's recorder stores nothing for it during the test
    private static readonly DateTime Start = new DateTime(DateTime.UtcNow.Date.AddDays(1).Ticks, DateTimeKind.Utc).AddHours(12);

    private static readonly JsonSchema HistorySchema = ContractSchemas.File("EventHistory.v1.json");
    private static readonly JsonSchema PeaksSchema = ContractSchemas.File("HistoryPeaks.v1.json");

    private readonly ApiFactory _factory = new ApiFactory();
    private readonly HttpClient _client;

    public HistoryEndpointTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetHistory_StoredMoments_Returns200MatchingTheContract()
    {
        Guid eventId = await CreateEventAsync();
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");
        await StoreAsync(eventId, Start, 10, (zoneId, 4));
        await StoreAsync(eventId, Start.AddSeconds(30), 12, (zoneId, 5));

        HttpResponseMessage response = await _client.GetAsync(HistoryUrl(eventId, Start, Start.AddHours(1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertValid(HistorySchema, body);
        Assert.Equal(eventId, body.GetProperty("eventId").GetGuid());
        JsonElement[] entries = body.GetProperty("entries").EnumerateArray().ToArray();
        Assert.Equal([10, 12], entries.Select(entry => entry.GetProperty("participantCount").GetInt32()));
        Assert.Equal(Start, entries[0].GetProperty("timestamp").GetDateTime().ToUniversalTime());
        JsonElement zone = Assert.Single(entries[1].GetProperty("zones").EnumerateArray());
        Assert.Equal((zoneId, 5), (zone.GetProperty("zoneId").GetGuid(), zone.GetProperty("participantCount").GetInt32()));
    }

    [Fact]
    public async Task GetHistory_NothingStored_Returns200WithNoEntries()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.GetAsync(HistoryUrl(eventId, Start, Start.AddHours(1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertValid(HistorySchema, body);
        Assert.Equal(0, body.GetProperty("entries").GetArrayLength());
    }

    [Fact]
    public async Task GetPeaks_StoredMoments_Returns200MatchingTheContract()
    {
        Guid eventId = await CreateEventAsync();
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");
        await StoreAsync(eventId, Start, 10, (zoneId, 9));
        await StoreAsync(eventId, Start.AddSeconds(30), 12, (zoneId, 5));

        HttpResponseMessage response = await _client.GetAsync(PeaksUrl(eventId, Start, Start.AddDays(1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertValid(PeaksSchema, body);
        Assert.Equal(12, body.GetProperty("event").GetProperty("participantCount").GetInt32());
        Assert.Equal(Start.AddSeconds(30), body.GetProperty("event").GetProperty("timestamp").GetDateTime().ToUniversalTime());
        JsonElement zone = Assert.Single(body.GetProperty("zones").EnumerateArray());
        Assert.Equal((zoneId, 9), (zone.GetProperty("zoneId").GetGuid(), zone.GetProperty("participantCount").GetInt32()));
    }

    // "event" is required in the contract, so it is sent as null, not left out
    [Fact]
    public async Task GetPeaks_NothingStored_SendsEventAsNull()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.GetAsync(PeaksUrl(eventId, Start, Start.AddDays(1)));

        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertValid(PeaksSchema, body);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("event").ValueKind);
        Assert.Equal(0, body.GetProperty("zones").GetArrayLength());
    }

    [Theory]
    [InlineData("history")]
    [InlineData("history/peaks")]
    public async Task UnknownEvent_Returns404EventNotFound(string path)
    {
        HttpResponseMessage response = await _client.GetAsync(
            $"/events/{Guid.NewGuid()}/{path}?from={Iso(Start)}&to={Iso(Start.AddHours(1))}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Event not found", problem.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("history", "", "to")]
    [InlineData("history/peaks", "", "to")]
    [InlineData("history", "from", "")]
    [InlineData("history/peaks", "from", "")]
    public async Task MissingFromOrTo_Returns400KeyedByIt(string path, string withFrom, string withTo)
    {
        Guid eventId = await CreateEventAsync();
        List<string> query = [];
        if (withFrom != "") query.Add($"from={Iso(Start)}");
        if (withTo != "") query.Add($"to={Iso(Start.AddHours(1))}");

        HttpResponseMessage response = await _client.GetAsync($"/events/{eventId}/{path}?{string.Join('&', query)}");

        await AssertBadRequestAsync(response, withFrom == "" ? "from" : "to");
    }

    [Theory]
    [InlineData("history")]
    [InlineData("history/peaks")]
    public async Task ToNotAfterFrom_Returns400KeyedByTo(string path)
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.GetAsync($"/events/{eventId}/{path}?from={Iso(Start)}&to={Iso(Start)}");

        await AssertBadRequestAsync(response, "to");
    }

    [Fact]
    public async Task FromNotADate_Returns400KeyedByFrom()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.GetAsync($"/events/{eventId}/history?from=yesterday&to={Iso(Start)}");

        await AssertBadRequestAsync(response, "from");
    }

    [Fact]
    public async Task WithoutToken_Returns401()
    {
        Guid eventId = await CreateEventAsync();
        using HttpClient anonymous = _factory.CreateClient();

        HttpResponseMessage response = await anonymous.GetAsync(HistoryUrl(eventId, Start, Start.AddHours(1)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task AssertBadRequestAsync(HttpResponseMessage response, string key)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(key, out _), problem.ToString());
    }

    private static void AssertValid(JsonSchema schema, JsonElement json)
    {
        EvaluationResults result = schema.Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, json.ToString());
    }

    private async Task StoreAsync(Guid eventId, DateTime timestamp, int count, params (Guid ZoneId, int Count)[] zones)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        IHistoryRepository history = scope.ServiceProvider.GetRequiredService<IHistoryRepository>();
        await history.SaveAsync(
            [new HistoryEntry(eventId, timestamp, count)],
            zones.Select(zone => new ZoneHistoryEntry(zone.ZoneId, timestamp, zone.Count)).ToList(),
            CancellationToken.None);
    }

    private static string HistoryUrl(Guid eventId, DateTime from, DateTime to) =>
        $"/events/{eventId}/history?from={Iso(from)}&to={Iso(to)}";

    private static string PeaksUrl(Guid eventId, DateTime from, DateTime to) =>
        $"/events/{eventId}/history/peaks?from={Iso(from)}&to={Iso(to)}";

    private static string Iso(DateTime utc) => Uri.EscapeDataString(utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));

    private async Task<Guid> CreateEventAsync()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", new
        {
            name = "Testfestival",
            startTime = Start,
            endTime = Start.AddDays(2),
            sendIntervalSeconds = 30,
            area = Rectangle(South, North, West, East)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
    }

    private async Task<Guid> CreateZoneAsync(Guid eventId, string name)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones", new
        {
            name,
            area = Rectangle(55.672, 55.676, 12.565, 12.570)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("zoneId").GetGuid();
    }

    private static object[] Rectangle(double south, double north, double west, double east) =>
    [
        new { latitude = south, longitude = west },
        new { latitude = south, longitude = east },
        new { latitude = north, longitude = east },
        new { latitude = north, longitude = west }
    ];
}
