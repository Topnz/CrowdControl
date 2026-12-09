using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-34 over HTTP against the real Api (routing, controller, EventService, domain and
/// InMemoryEventRepository together): PUT /events/{eventId}/zones/{zoneId}.
/// </summary>
public class EditZoneEndpointTests : IDisposable
{
    // The event's area: a square in Copenhagen, about 1.1 x 1.3 km
    private const double South = 55.670;
    private const double North = 55.680;
    private const double West = 12.560;
    private const double East = 12.580;

    private static readonly JsonSchema ZoneSchema = ContractSchemas.Common("Zone");

    private readonly ApiFactory _factory = new ApiFactory();
    private readonly HttpClient _client;

    public EditZoneEndpointTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task EditZone_NewNameAreaAndCapacity_Returns200WithTheZoneAndGetShowsIt()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("Arena", Rectangle(55.671, 55.676, 12.561, 12.571), 500));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertMatchesZoneContract(zone);
        Assert.Equal(zoneId, zone.GetProperty("zoneId").GetGuid());
        Assert.Equal("Arena", zone.GetProperty("name").GetString());
        Assert.Equal(500, zone.GetProperty("capacity").GetInt32());

        JsonElement stored = Assert.Single(await ZonesAsync(eventId));
        Assert.Equal("Arena", stored.GetProperty("name").GetString());
        Assert.Equal(55.671, stored.GetProperty("area")[0].GetProperty("latitude").GetDouble());
    }

    // Left out, the capacity is removed (EditZoneRequest.v1.json)
    [Fact]
    public async Task EditZone_WithoutCapacity_RemovesIt()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen", 500);

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("Foran scenen", DefaultZoneArea(), null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement stored = Assert.Single(await ZonesAsync(eventId));
        Assert.True(!stored.TryGetProperty("capacity", out JsonElement capacity) || capacity.ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task EditZone_OwnNameInOtherCase_Returns200()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("FORAN SCENEN", DefaultZoneArea(), null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task EditZone_NameOfAnotherZone_Returns400WithNameAndKeepsTheZone()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");
        await CreateZoneAsync(eventId, "Bagved");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("bagved", DefaultZoneArea(), null));

        await AssertValidationErrorAsync(response, "name");
        Assert.Contains(await ZonesAsync(eventId), zone => zone.GetProperty("name").GetString() == "Foran scenen");
    }

    [Fact]
    public async Task EditZone_AreaOutsideTheEvent_Returns400WithArea()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("Foran scenen", Rectangle(55.690, 55.695, 12.565, 12.570), null));

        await AssertValidationErrorAsync(response, "area");
    }

    [Fact]
    public async Task EditZone_CapacityZero_Returns400WithCapacity()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("Foran scenen", DefaultZoneArea(), 0));

        await AssertValidationErrorAsync(response, "capacity");
    }

    [Fact]
    public async Task EditZone_UnknownZone_Returns404ZoneNotFound()
    {
        Guid eventId = await CreateEventAsync("Testfestival");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}/zones/{Guid.NewGuid()}",
            ZoneRequest("Arena", DefaultZoneArea(), null));

        await AssertNotFoundAsync(response, "Zone not found");
    }

    [Fact]
    public async Task EditZone_ZoneOfAnotherEvent_Returns404AndKeepsTheZone()
    {
        Guid firstId = await CreateEventAsync("Første");
        Guid secondId = await CreateEventAsync("Anden");
        Guid zoneOfSecond = await CreateZoneAsync(secondId, "Foran scenen");

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{firstId}/zones/{zoneOfSecond}",
            ZoneRequest("Arena", DefaultZoneArea(), null));

        await AssertNotFoundAsync(response, "Zone not found");
        Assert.Equal("Foran scenen", Assert.Single(await ZonesAsync(secondId)).GetProperty("name").GetString());
    }

    [Fact]
    public async Task EditZone_UnknownEvent_Returns404EventNotFound()
    {
        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{Guid.NewGuid()}/zones/{Guid.NewGuid()}",
            ZoneRequest("Arena", DefaultZoneArea(), null));

        await AssertNotFoundAsync(response, "Event not found");
    }

    // The route was POST before ID-34 was finished; the contract says PUT
    [Fact]
    public async Task EditZone_WithPost_Returns405()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones/{zoneId}",
            ZoneRequest("Arena", DefaultZoneArea(), null));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        List<string> keys = problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
        Assert.Contains(keys, key => string.Equals(key, field, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response, string title)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(title, problem.GetProperty("title").GetString());
    }

    private static void AssertMatchesZoneContract(JsonElement zone)
    {
        EvaluationResults result = ZoneSchema.Evaluate(zone, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List,
            RequireFormatValidation = true
        });

        Assert.True(result.IsValid, $"The 200 body does not match Zone in common.v1.json:\n{zone}");
    }

    private async Task<List<JsonElement>> ZonesAsync(Guid eventId)
    {
        JsonElement json = await _client.GetFromJsonAsync<JsonElement>($"/events/{eventId}");
        return json.GetProperty("zones").EnumerateArray().ToList();
    }

    private async Task<Guid> CreateZoneAsync(Guid eventId, string name, int? capacity = null)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones",
            ZoneRequest(name, DefaultZoneArea(), capacity));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        return zone.GetProperty("zoneId").GetGuid();
    }

    private async Task<Guid> CreateEventAsync(string name)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", new
        {
            name,
            startTime = Start,
            endTime = Start.AddHours(12),
            sendIntervalSeconds = 10,
            area = Rectangle(South, North, West, East)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
    }

    private static readonly DateTimeOffset Start =
        new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1).AddHours(10), TimeSpan.Zero);

    private static object ZoneRequest(string name, object[] area, int? capacity)
    {
        return new { name, area, capacity };
    }

    private static object[] DefaultZoneArea() => Rectangle(55.672, 55.675, 12.565, 12.570);

    private static object[] Rectangle(double south, double north, double west, double east)
    {
        return
        [
            new { latitude = south, longitude = west },
            new { latitude = north, longitude = west },
            new { latitude = north, longitude = east },
            new { latitude = south, longitude = east }
        ];
    }
}
