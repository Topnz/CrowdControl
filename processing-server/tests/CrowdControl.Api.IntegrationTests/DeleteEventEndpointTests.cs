using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-35 over HTTP against the real Api (routing, controller, EventService and
/// InMemoryEventRepository together): DELETE /events/{eventId}.
/// </summary>
public class DeleteEventEndpointTests : IDisposable
{
    private readonly ApiFactory _factory = new ApiFactory();
    private readonly HttpClient _client;

    public DeleteEventEndpointTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task DeleteEvent_ExistingEvent_Returns204WithoutBodyAndTheEventIsGone()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        HttpResponseMessage zone = await _client.PostAsJsonAsync($"/events/{eventId}/zones", new
        {
            name = "Foran scenen",
            area = Rectangle(55.672, 55.675, 12.565, 12.570)
        });
        Assert.Equal(HttpStatusCode.Created, zone.StatusCode);

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/events/{eventId}")).StatusCode);
    }

    // The dashboard's lists (GET /events) and ingestion-server's sync (GET /events/active) no longer have it
    [Fact]
    public async Task DeleteEvent_ExistingEvent_IsGoneFromBothListsAndTheOtherEventIsKept()
    {
        Guid deletedId = await CreateEventAsync("Slettes");
        Guid keptId = await CreateEventAsync("Bliver");

        await _client.DeleteAsync($"/events/{deletedId}");

        Assert.Equal([keptId], await EventIdsAsync("/events"));
        Assert.Equal([keptId], await EventIdsAsync("/events/active"));
    }

    [Fact]
    public async Task DeleteEvent_Twice_SecondTimeReturns404()
    {
        Guid eventId = await CreateEventAsync("Testfestival");
        await _client.DeleteAsync($"/events/{eventId}");

        HttpResponseMessage response = await _client.DeleteAsync($"/events/{eventId}");

        await AssertEventNotFoundAsync(response);
    }

    [Fact]
    public async Task DeleteEvent_UnknownEvent_Returns404ProblemDetails()
    {
        HttpResponseMessage response = await _client.DeleteAsync($"/events/{Guid.NewGuid()}");

        await AssertEventNotFoundAsync(response);
    }

    // ":guid" on the route, like GET and PUT
    [Fact]
    public async Task DeleteEvent_IdThatIsNotAGuid_Returns404()
    {
        HttpResponseMessage response = await _client.DeleteAsync("/events/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task AssertEventNotFoundAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Event not found", problem.GetProperty("title").GetString());
    }

    private async Task<List<Guid>> EventIdsAsync(string path)
    {
        JsonElement events = await _client.GetFromJsonAsync<JsonElement>(path);
        return events.EnumerateArray().Select(e => e.GetProperty("eventId").GetGuid()).ToList();
    }

    private async Task<Guid> CreateEventAsync(string name)
    {
        DateTimeOffset start = DateTimeOffset.UtcNow.AddHours(1);
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", new
        {
            name,
            startTime = start,
            endTime = start.AddHours(12),
            sendIntervalSeconds = 10,
            area = Rectangle(55.670, 55.680, 12.560, 12.580)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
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
