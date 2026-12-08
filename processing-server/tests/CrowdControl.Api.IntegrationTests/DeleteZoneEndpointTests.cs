using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-36 over HTTP against the real Api (routing, controller, EventService, domain and
/// InMemoryEventRepository together): DELETE /events/{eventId}/zones/{zoneId}.
/// </summary>
public class DeleteZoneEndpointTests : IDisposable
{
    // The event's area: a square in Copenhagen, about 1.1 x 1.3 km
    private const double South = 55.670;
    private const double North = 55.680;
    private const double West = 12.560;
    private const double East = 12.580;

    private readonly ApiFactory _factory = new ApiFactory();
    private readonly HttpClient _client;

    public DeleteZoneEndpointTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task DeleteZone_ExistingZone_Returns204WithoutBodyAndOnlyThatZoneIsGone()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid removedId = await CreateZoneAsync(eventId, "Foran scenen");
        Guid keptId = await CreateZoneAsync(eventId, "Bagved");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}/zones/{removedId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal([keptId], await ZoneIdsAsync($"/events/{eventId}", eventId));
    }

    // Ingestion-server's sync (GET /events/active) and the dashboard's lists (GET /events) no longer have it
    [Fact]
    public async Task DeleteZone_ExistingZone_IsGoneFromBothLists()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");

        await _client.DeleteAsync($"/events/{eventId}/zones/{zoneId}");

        Assert.Empty(await ZoneIdsAsync("/events/active", eventId));
        Assert.Empty(await ZoneIdsAsync("/events", eventId));
    }

    [Fact]
    public async Task DeleteZone_ThenCreateAZoneWithTheSameName_Returns201()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");
        await _client.DeleteAsync($"/events/{eventId}/zones/{zoneId}");

        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones", ZoneRequest("Foran scenen"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Editing the event afterwards must keep the remaining zones (UpdateAsync now deletes missing zones)
    [Fact]
    public async Task DeleteZone_ThenEditTheEvent_KeepsTheRemainingZone()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid removedId = await CreateZoneAsync(eventId, "Foran scenen");
        Guid keptId = await CreateZoneAsync(eventId, "Bagved");
        await _client.DeleteAsync($"/events/{eventId}/zones/{removedId}");

        HttpResponseMessage edited = await _client.PutAsJsonAsync($"/events/{eventId}", EventRequest("Omdøbt festival"));

        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        Assert.Equal([keptId], await ZoneIdsAsync($"/events/{eventId}", eventId));
    }

    [Fact]
    public async Task DeleteZone_Twice_SecondTimeReturns404ZoneNotFound()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        Guid zoneId = await CreateZoneAsync(eventId, "Foran scenen");
        await _client.DeleteAsync($"/events/{eventId}/zones/{zoneId}");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}/zones/{zoneId}");

        await AssertNotFoundAsync(response, "Zone not found");
    }

    [Fact]
    public async Task DeleteZone_UnknownZone_Returns404ZoneNotFound()
    {
        Guid eventId = await CreateEventAsync("Testfestival");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}/zones/{Guid.NewGuid()}");

        await AssertNotFoundAsync(response, "Zone not found");
    }

    [Fact]
    public async Task DeleteZone_ZoneOfAnotherEvent_Returns404AndKeepsTheZone()
    {
        Guid firstId = await CreateEventAsync("Første");
        Guid secondId = await CreateEventAsync("Anden");
        Guid zoneOfSecond = await CreateZoneAsync(secondId, "Foran scenen");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{firstId}/zones/{zoneOfSecond}");

        await AssertNotFoundAsync(response, "Zone not found");
        Assert.Equal([zoneOfSecond], await ZoneIdsAsync($"/events/{secondId}", secondId));
    }

    [Fact]
    public async Task DeleteZone_UnknownEvent_Returns404EventNotFound()
    {
        HttpResponseMessage response = await _client.DeleteAsync($"/events/{Guid.NewGuid()}/zones/{Guid.NewGuid()}");

        await AssertNotFoundAsync(response, "Event not found");
    }

    // ":guid" on both route values, like the other routes
    [Fact]
    public async Task DeleteZone_ZoneIdThatIsNotAGuid_Returns404()
    {
        Guid eventId = await CreateEventAsync("Testfestival");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}/zones/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response, string title)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(title, problem.GetProperty("title").GetString());
    }

    // The zone IDs of one event, from GET /events/{id} (an object) or a list endpoint (an array)
    private async Task<List<Guid>> ZoneIdsAsync(string path, Guid eventId)
    {
        JsonElement json = await _client.GetFromJsonAsync<JsonElement>(path);
        JsonElement eventJson = json.ValueKind == JsonValueKind.Array
            ? json.EnumerateArray().Single(e => e.GetProperty("eventId").GetGuid() == eventId)
            : json;
        return eventJson.GetProperty("zones").EnumerateArray().Select(zone => zone.GetProperty("zoneId").GetGuid()).ToList();
    }

    private async Task<Guid> CreateZoneAsync(Guid eventId, string name)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync($"/events/{eventId}/zones", ZoneRequest(name));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        return zone.GetProperty("zoneId").GetGuid();
    }

    private async Task<Guid> CreateEventAsync(string name)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", EventRequest(name));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
    }

    // The same times every call (rounded to the minute), so PUT does not clash with another event
    private static readonly DateTimeOffset Start =
        new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1).AddHours(10), TimeSpan.Zero);

    private static object EventRequest(string name)
    {
        return new
        {
            name,
            startTime = Start,
            endTime = Start.AddHours(12),
            sendIntervalSeconds = 10,
            area = Rectangle(South, North, West, East)
        };
    }

    private static object ZoneRequest(string name)
    {
        return new { name, area = Rectangle(55.672, 55.675, 12.565, 12.570) };
    }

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
