using System.Net;
using System.Text;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// HttpEventsApi turns the Api's answers into DTOs or exceptions. The Api is replaced by a
/// stub HttpMessageHandler that returns a fixed answer and remembers the request, so no server runs.
/// </summary>
public class HttpEventsApiTests
{
    private static readonly ApiAddress Api = new ApiAddress(new Uri("http://localhost:5262"));
    private static readonly Guid EventId = new Guid("0193a5c4-7b2e-7c1a-9f00-000000000001");

    [Fact]
    public async Task CreateEventAsync_201_SendsPostAndReturnsTheEvent()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.Created,
            "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"name\":\"Roskilde\",\"startTime\":\"2026-12-01T10:00:00Z\","
            + "\"endTime\":\"2026-12-03T22:00:00Z\",\"sendIntervalSeconds\":10,\"area\":[],\"zones\":[]}");

        EventDto result = await CreateApi(handler).CreateEventAsync(CreateRequest());

        Assert.Equal(EventId, result.EventId);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("http://localhost:5262/events", handler.Request.RequestUri!.ToString());
        Assert.Contains("\"sendIntervalSeconds\":10", handler.RequestBody);
    }

    [Fact]
    public async Task CreateEventAsync_400_ThrowsValidation()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"status\":400,\"errors\":{\"endTime\":[\"End time must be in the future\"]}}", "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => CreateApi(handler).CreateEventAsync(CreateRequest()));

        Assert.Equal(["End time must be in the future"], exception.For("endTime"));
    }

    [Fact]
    public async Task CreateEventAsync_400_JsonPathKeysGetTheFieldsKey()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"status\":400,\"errors\":{\"$.startTime\":[\"The JSON value could not be converted\"],\"request\":[\"The request field is required.\"]}}",
            "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => CreateApi(handler).CreateEventAsync(CreateRequest()));

        Assert.Equal(["The JSON value could not be converted"], exception.For("startTime"));
        Assert.Equal(["The request field is required."], exception.For("request"));
    }

    [Fact]
    public async Task CreateEventAsync_404_ThrowsHttpRequestException()
    {
        // POST /events is not about an existing event, so a 404 is not EventNotFoundException
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateApi(handler).CreateEventAsync(CreateRequest()));
    }

    [Fact]
    public async Task CreateEventAsync_500_ThrowsHttpRequestException()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateApi(handler).CreateEventAsync(CreateRequest()));
    }

    private static CreateEventRequestDto CreateRequest()
    {
        return new CreateEventRequestDto
        {
            Name = "Roskilde",
            StartTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            EndTime = new DateTimeOffset(2026, 12, 3, 22, 0, 0, TimeSpan.Zero),
            SendIntervalSeconds = 10,
            Area = Request().Area
        };
    }

    [Fact]
    public async Task GetEventAsync_200_ReturnsTheEvent()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK,
            "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"name\":\"Roskilde\",\"startTime\":\"2026-12-01T10:00:00Z\","
            + "\"endTime\":\"2026-12-03T22:00:00Z\",\"sendIntervalSeconds\":10,\"area\":[],\"zones\":[]}");

        EventDto result = await CreateApi(handler).GetEventAsync(EventId);

        Assert.Equal("Roskilde", result.Name);
        Assert.Equal(HttpMethod.Get, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}", handler.Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task GetEventAsync_404_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"title\":\"Event not found\",\"status\":404}", "application/problem+json");

        EventNotFoundException exception = await Assert.ThrowsAsync<EventNotFoundException>(
            () => CreateApi(handler).GetEventAsync(EventId));

        Assert.Equal(EventId, exception.EventId);
    }

    [Fact]
    public async Task CreateZoneAsync_201_ReturnsTheZoneAndSendsCamelCase()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.Created,
            "{\"zoneId\":\"0193a5c4-7b2e-7c1a-9f00-000000000002\",\"name\":\"Orange Scene\",\"area\":[]}");

        ZoneDto zone = await CreateApi(handler).CreateZoneAsync(EventId, Request());

        Assert.Equal("Orange Scene", zone.Name);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}/zones", handler.Request.RequestUri!.ToString());
        Assert.Contains("\"name\":\"Orange Scene\"", handler.RequestBody);
        Assert.Contains("\"latitude\":", handler.RequestBody);
    }

    // The Api mixes "Name"/"Area[1].Latitude" (DTO attributes) and "name"/"area" (domain); the
    // adapter gives them a lower-case first letter in every part and merges the messages
    [Fact]
    public async Task CreateZoneAsync_400_ThrowsValidationWithNormalizedKeys()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"title\":\"One or more validation errors occurred.\",\"status\":400,\"errors\":{"
            + "\"Name\":[\"The Name field is required.\"],"
            + "\"name\":[\"The event already has a zone named \\\"X\\\"\"],"
            + "\"Area[1].Latitude\":[\"Out of range\"],"
            + "\"area\":[\"The zone must lie inside the event's area\"]}}",
            "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => CreateApi(handler).CreateZoneAsync(EventId, Request()));

        Assert.Equal(2, exception.For("name").Count);
        Assert.Equal(["The zone must lie inside the event's area"], exception.For("area"));
        Assert.Equal(["Out of range"], exception.For("area[1].latitude"));
        Assert.Empty(exception.For("Name"));
    }

    [Fact]
    public async Task CreateZoneAsync_404_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound, "{}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).CreateZoneAsync(EventId, Request()));
    }

    [Fact]
    public async Task CreateZoneAsync_500_ThrowsHttpRequestException()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateApi(handler).CreateZoneAsync(EventId, Request()));
    }

    [Fact]
    public async Task EditEventAsync_200_SendsPutAndReturnsTheEvent()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK,
            "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"name\":\"Roskilde 2\",\"startTime\":\"2026-12-01T10:00:00Z\","
            + "\"endTime\":\"2026-12-03T22:00:00Z\",\"sendIntervalSeconds\":20,\"area\":[],\"zones\":[]}");

        EventDto result = await CreateApi(handler).EditEventAsync(EventId, EditRequest());

        Assert.Equal("Roskilde 2", result.Name);
        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}", handler.Request.RequestUri!.ToString());
        Assert.Contains("\"sendIntervalSeconds\":20", handler.RequestBody);
    }

    [Fact]
    public async Task EditEventAsync_400_ThrowsValidation()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"status\":400,\"errors\":{\"endTime\":[\"The end time must be after the start time\"]}}",
            "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => CreateApi(handler).EditEventAsync(EventId, EditRequest()));

        Assert.Equal(["The end time must be after the start time"], exception.For("endTime"));
    }

    [Fact]
    public async Task EditEventAsync_404_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound, "{}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).EditEventAsync(EventId, EditRequest()));
    }

    private static readonly Guid ZoneId = new Guid("0193a5c4-7b2e-7c1a-9f00-0000000000a1");

    [Fact]
    public async Task DeleteEventAsync_204_SendsDelete()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NoContent, "");

        await CreateApi(handler).DeleteEventAsync(EventId);

        Assert.Equal(HttpMethod.Delete, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}", handler.Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task DeleteEventAsync_404_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"status\":404,\"title\":\"Event not found\"}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).DeleteEventAsync(EventId));
    }

    [Fact]
    public async Task DeleteEventAsync_500_ThrowsHttpRequestException()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateApi(handler).DeleteEventAsync(EventId));
    }

    [Fact]
    public async Task DeleteZoneAsync_204_SendsDeleteForTheZone()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NoContent, "");

        await CreateApi(handler).DeleteZoneAsync(EventId, ZoneId);

        Assert.Equal(HttpMethod.Delete, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}/zones/{ZoneId}", handler.Request.RequestUri!.ToString());
    }

    [Fact]
    public async Task DeleteZoneAsync_404ZoneNotFound_ThrowsZoneNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"status\":404,\"title\":\"Zone not found\"}", "application/problem+json");

        ZoneNotFoundException exception = await Assert.ThrowsAsync<ZoneNotFoundException>(
            () => CreateApi(handler).DeleteZoneAsync(EventId, ZoneId));

        Assert.Equal(ZoneId, exception.ZoneId);
    }

    [Fact]
    public async Task DeleteZoneAsync_404EventNotFound_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"status\":404,\"title\":\"Event not found\"}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).DeleteZoneAsync(EventId, ZoneId));
    }

    [Fact]
    public async Task DeleteZoneAsync_404WithoutBody_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound, "");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).DeleteZoneAsync(EventId, ZoneId));
    }

    [Fact]
    public async Task EditZoneAsync_200_SendsPutForTheZoneAndReturnsIt()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK,
            $"{{\"zoneId\":\"{ZoneId}\",\"name\":\"Arena\",\"area\":[],\"capacity\":500}}");

        ZoneDto zone = await CreateApi(handler).EditZoneAsync(EventId, ZoneId,
            new EditZoneRequestDto { Name = "Arena", Area = Request().Area, Capacity = 500 });

        Assert.Equal(HttpMethod.Put, handler.Request!.Method);
        Assert.Equal($"http://localhost:5262/events/{EventId}/zones/{ZoneId}", handler.Request.RequestUri!.ToString());
        Assert.Contains("\"capacity\":500", handler.RequestBody);
        Assert.Equal("Arena", zone.Name);
    }

    [Fact]
    public async Task EditZoneAsync_404ZoneNotFound_ThrowsZoneNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"status\":404,\"title\":\"Zone not found\"}", "application/problem+json");

        await Assert.ThrowsAsync<ZoneNotFoundException>(() => CreateApi(handler).EditZoneAsync(EventId, ZoneId,
            new EditZoneRequestDto { Name = "Arena", Area = Request().Area }));
    }

    [Fact]
    public async Task EditZoneAsync_404EventNotFound_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound,
            "{\"status\":404,\"title\":\"Event not found\"}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(() => CreateApi(handler).EditZoneAsync(EventId, ZoneId,
            new EditZoneRequestDto { Name = "Arena", Area = Request().Area }));
    }

    [Fact]
    public async Task EditZoneAsync_400_ThrowsWithTheField()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"status\":400,\"errors\":{\"name\":[\"The event already has a zone named \\\"Arena\\\"\"]}}", "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(() => CreateApi(handler).EditZoneAsync(EventId, ZoneId,
            new EditZoneRequestDto { Name = "Arena", Area = Request().Area }));

        Assert.Single(exception.For("name"));
    }

    private static EditEventRequestDto EditRequest()
    {
        return new EditEventRequestDto
        {
            Name = "Roskilde 2",
            StartTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            EndTime = new DateTimeOffset(2026, 12, 3, 22, 0, 0, TimeSpan.Zero),
            SendIntervalSeconds = 20,
            Area = Request().Area
        };
    }

    private static HttpEventsApi CreateApi(StubHandler handler)
    {
        return new HttpEventsApi(Api, new HttpClient(handler));
    }

    private static CreateZoneRequestDto Request()
    {
        return new CreateZoneRequestDto
        {
            Name = "Orange Scene",
            Area =
            [
                new GeoPointDto { Latitude = 55.616, Longitude = 12.072 },
                new GeoPointDto { Latitude = 55.618, Longitude = 12.072 },
                new GeoPointDto { Latitude = 55.618, Longitude = 12.076 }
            ]
        };
    }

    private sealed class StubHandler(HttpStatusCode status, string body, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string RequestBody { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            if (request.Content != null)
            {
                RequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}
