using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-25 over HTTP against the real Api (routing, model validation, controller, EventService,
/// domain and InMemoryEventRepository together): GET /events/{eventId} and
/// POST /events/{eventId}/zones. The bodies are written as plain JSON, as the dashboard sends
/// them, so a renamed DTO property makes these tests fail too.
/// </summary>
public class ZoneEndpointTests : IDisposable
{
    // The event's area: a square in Copenhagen, about 1.1 x 1.3 km
    private const double South = 55.670;
    private const double North = 55.680;
    private const double West = 12.560;
    private const double East = 12.580;

    private static readonly JsonSchema ZoneSchema = ContractSchemas.Common("Zone");

    private readonly ApiFactory _factory = new ApiFactory();
    private readonly HttpClient _client;

    public ZoneEndpointTests()
    {
        _client = _factory.CreateSignedInClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task CreateZone_ValidZone_Returns201WithLocationAndTheZone()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        Guid zoneId = zone.GetProperty("zoneId").GetGuid();
        Assert.NotEqual(Guid.Empty, zoneId);
        Assert.Equal("Foran scenen", zone.GetProperty("name").GetString());
        Assert.Equal(4, zone.GetProperty("area").GetArrayLength());
        Assert.Equal($"/events/{eventId}/zones/{zoneId}", response.Headers.Location?.OriginalString);
        AssertMatchesZoneContract(zone);
    }

    [Fact]
    public async Task GetEvent_AfterCreatingAZone_ContainsTheZone()
    {
        Guid eventId = await CreateEventAsync();
        HttpResponseMessage created = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));
        Guid zoneId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("zoneId").GetGuid();

        HttpResponseMessage response = await _client.GetAsync($"/events/{eventId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement eventJson = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(eventId, eventJson.GetProperty("eventId").GetGuid());
        JsonElement zone = Assert.Single(eventJson.GetProperty("zones").EnumerateArray());
        Assert.Equal(zoneId, zone.GetProperty("zoneId").GetGuid());
        Assert.Equal("Foran scenen", zone.GetProperty("name").GetString());
    }

    // ID-27: the capacity is saved and sent back, in the 201 and in GET /events/{eventId}
    [Fact]
    public async Task CreateZone_WithCapacity_ReturnsAndKeepsTheCapacity()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones",
            new { name = "Foran scenen", area = Rectangle(55.672, 55.675, 12.565, 12.570), capacity = 500 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(500, zone.GetProperty("capacity").GetInt32());
        AssertMatchesZoneContract(zone);

        JsonElement eventJson = await _client.GetFromJsonAsync<JsonElement>($"/events/{eventId}");
        JsonElement stored = Assert.Single(eventJson.GetProperty("zones").EnumerateArray());
        Assert.Equal(500, stored.GetProperty("capacity").GetInt32());
    }

    [Fact]
    public async Task CreateZone_WithoutCapacity_SendsCapacityNull()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        JsonElement zone = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, zone.GetProperty("capacity").ValueKind);
        AssertMatchesZoneContract(zone);
    }

    // Checked by the DTO's [Range] before the controller runs, so the key is the DTO's "Capacity"
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateZone_CapacityBelowOne_Returns400WithCapacity(int capacity)
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones",
            new { name = "Foran scenen", area = Rectangle(55.672, 55.675, 12.565, 12.570), capacity });

        await AssertValidationErrorAsync(response, "Capacity");
    }

    // Overlapping zones are allowed (ID-25, decision 3), and a zone may be the whole area (decision 2)
    [Fact]
    public async Task CreateZone_OverlappingZoneAndTheWholeArea_AreBothCreated()
    {
        Guid eventId = await CreateEventAsync();
        await _client.PostAsJsonAsync($"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Hele pladsen", Rectangle(South, North, West, East)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("Foran scenen")]
    [InlineData("FORAN SCENEN")]
    public async Task CreateZone_NameAlreadyUsedIgnoringCase_Returns400WithName(string duplicateName)
    {
        Guid eventId = await CreateEventAsync();
        await _client.PostAsJsonAsync($"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest(duplicateName, Rectangle(55.676, 55.678, 12.572, 12.575)));

        await AssertValidationErrorAsync(response, "name");
    }

    [Fact]
    public async Task CreateZone_ZoneOutsideTheEvent_Returns400WithArea()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Udenfor", Rectangle(55.690, 55.695, 12.565, 12.570)));

        await AssertValidationErrorAsync(response, "area");
    }

    [Fact]
    public async Task CreateZone_ZoneShapedLikeABowTie_Returns400WithArea()
    {
        Guid eventId = await CreateEventAsync();
        object[] square = Rectangle(55.672, 55.675, 12.565, 12.570);

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("Sløjfe", [square[0], square[1], square[3], square[2]]));

        await AssertValidationErrorAsync(response, "area");
    }

    // Checked by the DTO's attributes before the controller runs, so the key is the DTO's "Area"
    [Fact]
    public async Task CreateZone_TwoCorners_Returns400()
    {
        Guid eventId = await CreateEventAsync();
        object[] square = Rectangle(55.672, 55.675, 12.565, 12.570);

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{eventId}/zones", ZoneRequest("To hjørner", [square[0], square[1]]));

        await AssertValidationErrorAsync(response, "Area");
    }

    [Fact]
    public async Task CreateZone_UnknownEvent_Returns404()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            $"/events/{Guid.NewGuid()}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        await AssertEventNotFoundAsync(response);
    }

    [Fact]
    public async Task GetEvent_UnknownEvent_Returns404()
    {
        HttpResponseMessage response = await _client.GetAsync($"/events/{Guid.NewGuid()}");

        await AssertEventNotFoundAsync(response);
    }

    // The routes use {eventId:guid}, so "active" is not taken for an event ID
    [Fact]
    public async Task GetActiveEvents_StillWorksNextToTheEventRoute()
    {
        Guid eventId = await CreateEventAsync();

        HttpResponseMessage response = await _client.GetAsync("/events/active");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement events = await response.Content.ReadFromJsonAsync<JsonElement>();
        JsonElement onlyEvent = Assert.Single(events.EnumerateArray());
        Assert.Equal(eventId, onlyEvent.GetProperty("eventId").GetGuid());
    }

    // GET /events (ID-24) sits on the same route as POST /events; an empty Api answers []
    [Fact]
    public async Task ListEvents_NoEvents_Returns200WithEmptyArray()
    {
        HttpResponseMessage response = await _client.GetAsync("/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement events = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, events.ValueKind);
        Assert.Empty(events.EnumerateArray());
    }

    // The listed event has its zones, like GET /events/{eventId}, so the dashboard needs no extra call
    [Fact]
    public async Task ListEvents_ReturnsTheCreatedEventWithItsZone()
    {
        Guid eventId = await CreateEventAsync();
        HttpResponseMessage created = await _client.PostAsJsonAsync($"/events/{eventId}/zones",
            ZoneRequest("Stage A", Rectangle(55.672, 55.674, 12.565, 12.570)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        HttpResponseMessage response = await _client.GetAsync("/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement events = await response.Content.ReadFromJsonAsync<JsonElement>();
        JsonElement onlyEvent = Assert.Single(events.EnumerateArray());
        Assert.Equal(eventId, onlyEvent.GetProperty("eventId").GetGuid());
        Assert.Equal("Stage A", Assert.Single(onlyEvent.GetProperty("zones").EnumerateArray()).GetProperty("name").GetString());
    }

    // PUT /events/{eventId} (ID-33): the zones are kept; the event is identified by the path only
    [Fact]
    public async Task EditEvent_ValidChange_Returns200AndKeepsTheZones()
    {
        Guid eventId = await CreateEventAsync();
        await _client.PostAsJsonAsync($"/events/{eventId}/zones", ZoneRequest("Foran scenen", Rectangle(55.672, 55.675, 12.565, 12.570)));

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{eventId}", EditRequest("Omdøbt festival"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement edited = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Omdøbt festival", edited.GetProperty("name").GetString());
        Assert.Equal(20, edited.GetProperty("sendIntervalSeconds").GetInt32());
        Assert.Equal("Foran scenen", Assert.Single(edited.GetProperty("zones").EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task EditEvent_UnknownEvent_Returns404()
    {
        Guid unknownId = Guid.NewGuid();

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/events/{unknownId}", EditRequest("Findes ikke"));

        await AssertEventNotFoundAsync(response);
    }

    [Fact]
    public async Task EditEvent_PathThatIsNotAGuid_Returns404()
    {
        HttpResponseMessage response = await _client.PutAsJsonAsync("/events/not-a-guid", EditRequest("X"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static object EditRequest(string name)
    {
        DateTimeOffset start = DateTimeOffset.UtcNow.AddHours(1);
        return new
        {
            name,
            startTime = start,
            endTime = start.AddHours(12),
            sendIntervalSeconds = 20,
            area = Rectangle(South, North, West, East)
        };
    }

    private async Task<Guid> CreateEventAsync()
    {
        DateTimeOffset start = DateTimeOffset.UtcNow.AddHours(1);
        HttpResponseMessage response = await _client.PostAsJsonAsync("/events", new
        {
            name = "Testfestival",
            startTime = start,
            endTime = start.AddHours(12),
            sendIntervalSeconds = 10,
            area = Rectangle(South, North, West, East)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return created.GetProperty("eventId").GetGuid();
    }

    private static object ZoneRequest(string name, object[] area)
    {
        return new { name, area };
    }

    private static object[] Rectangle(double south, double north, double west, double east)
    {
        return
        [
            new { latitude = south, longitude = west },
            new { latitude = south, longitude = east },
            new { latitude = north, longitude = east },
            new { latitude = north, longitude = west }
        ];
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string expectedKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        JsonElement errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty(expectedKey, out JsonElement messages),
            $"Expected an error for '{expectedKey}', got: {errors}");
        Assert.NotEqual(0, messages.GetArrayLength());
    }

    private static async Task AssertEventNotFoundAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Event not found", problem.GetProperty("title").GetString());
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
    }

    private static void AssertMatchesZoneContract(JsonElement zone)
    {
        EvaluationResults result = ZoneSchema.Evaluate(zone, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List,
            RequireFormatValidation = true
        });

        IEnumerable<string> errors = (result.Details ?? [])
            .Where(detail => detail.Errors != null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));
        Assert.True(result.IsValid, $"The 201 body does not match Zone in common.v1.json:\n{string.Join("\n", errors)}\n{zone}");
    }
}
