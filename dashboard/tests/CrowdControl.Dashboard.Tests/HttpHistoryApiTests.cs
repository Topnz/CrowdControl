using System.Net;
using System.Text;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// HttpHistoryApi (ID-37) asks the Api for an event's history and peaks with from and to as UTC
/// in ISO 8601, and turns the answers into DTOs or exceptions. The Api is replaced by a stub handler.
/// </summary>
public class HttpHistoryApiTests
{
    private static readonly ApiAddress Api = new ApiAddress(new Uri("http://localhost:5262"));
    private static readonly Guid EventId = new Guid("0193a5c4-7b2e-7c1a-9f00-000000000001");
    private static readonly DateTime From = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetHistoryAsync_200_AsksForTheRangeAndReturnsTheEntries()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK,
            "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"entries\":[{\"timestamp\":\"2026-07-01T12:00:30Z\",\"participantCount\":7,\"zones\":[]}]}");

        EventHistoryDto history = await new HttpHistoryApi(Api, new HttpClient(handler)).GetHistoryAsync(EventId, From, From.AddHours(1));

        Assert.Equal(7, Assert.Single(history.Entries).ParticipantCount);
        Uri uri = handler.Request!.RequestUri!;
        Assert.Equal($"/events/{EventId}/history", uri.AbsolutePath);
        Assert.Contains("from=2026-07-01T12", Uri.UnescapeDataString(uri.Query));
        Assert.Contains("to=2026-07-01T13:00:00.0000000Z", Uri.UnescapeDataString(uri.Query));
    }

    [Fact]
    public async Task GetPeaksAsync_200_AsksThePeaksPathAndReadsANullEventPeak()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK,
            "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"event\":null,\"zones\":[]}");

        HistoryPeaksDto peaks = await new HttpHistoryApi(Api, new HttpClient(handler)).GetPeaksAsync(EventId, From, From.AddDays(1));

        Assert.Null(peaks.Event);
        Assert.Equal($"/events/{EventId}/history/peaks", handler.Request!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task NotFound_ThrowsEventNotFound()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.NotFound, "{\"title\":\"Event not found\"}", "application/problem+json");

        await Assert.ThrowsAsync<EventNotFoundException>(
            () => new HttpHistoryApi(Api, new HttpClient(handler)).GetHistoryAsync(EventId, From, From.AddHours(1)));
    }

    [Fact]
    public async Task BadRequest_ThrowsValidationWithTheKey()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.BadRequest,
            "{\"status\":400,\"errors\":{\"to\":[\"The end of the range must be after its start.\"]}}", "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => new HttpHistoryApi(Api, new HttpClient(handler)).GetPeaksAsync(EventId, From, From));

        Assert.Equal(["The end of the range must be after its start."], exception.For("to"));
    }

    [Fact]
    public async Task ServerError_ThrowsHttpRequestException()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(
            () => new HttpHistoryApi(Api, new HttpClient(handler)).GetHistoryAsync(EventId, From, From.AddHours(1)));
    }

    private sealed class StubHandler(HttpStatusCode status, string body, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) });
        }
    }
}
