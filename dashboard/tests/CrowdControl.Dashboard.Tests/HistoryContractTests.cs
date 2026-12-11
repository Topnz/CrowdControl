using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using Json.Schema;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The dashboard's copy of the history DTOs (ID-37) against contracts/schemas/rest/EventHistory.v1.json
/// and HistoryPeaks.v1.json: the Api's JSON matches the schema and reads into the DTOs, and the DTOs
/// written back match it too. processing-server checks its own DTOs against the same schemas.
/// </summary>
public class HistoryContractTests
{
    private static readonly string ContractsFolder = Path.Combine(AppContext.BaseDirectory, "contracts");
    private static readonly JsonSerializerOptions WebJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    // Read once: a schema with an $id is registered globally when it is read
    private static readonly JsonSchema HistorySchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "EventHistory.v1.json")));
    private static readonly JsonSchema PeaksSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "HistoryPeaks.v1.json")));

    private const string EventId = "0193a5c4-7b2e-7c1a-9f00-000000000001";
    private const string ZoneId = "0193a5c4-7b2e-7c1a-9f00-000000000002";

    // GET /events/{eventId}/history, as the Api answers it
    private const string HistoryFromApi =
        "{\"eventId\":\"" + EventId + "\",\"entries\":["
        + "{\"timestamp\":\"2026-07-01T12:00:00Z\",\"participantCount\":10,\"zones\":[{\"zoneId\":\"" + ZoneId + "\",\"participantCount\":4}]},"
        + "{\"timestamp\":\"2026-07-01T12:00:30Z\",\"participantCount\":12,\"zones\":[{\"zoneId\":\"" + ZoneId + "\",\"participantCount\":5}]}]}";

    private const string PeaksFromApi =
        "{\"eventId\":\"" + EventId + "\",\"event\":{\"participantCount\":12,\"timestamp\":\"2026-07-01T12:00:30Z\"},"
        + "\"zones\":[{\"zoneId\":\"" + ZoneId + "\",\"participantCount\":5,\"timestamp\":\"2026-07-01T12:00:30Z\"}]}";

    private const string NoPeaksFromApi = "{\"eventId\":\"" + EventId + "\",\"event\":null,\"zones\":[]}";

    [Fact]
    public void EventHistory_FromTheApi_MatchesTheContractAndReadsIntoTheDto()
    {
        AssertValid(HistorySchema, JsonDocument.Parse(HistoryFromApi).RootElement);

        EventHistoryDto history = JsonSerializer.Deserialize<EventHistoryDto>(HistoryFromApi, WebJson)!;

        Assert.Equal(new Guid(EventId), history.EventId);
        Assert.Equal([10, 12], history.Entries.Select(entry => entry.ParticipantCount));
        Assert.Equal(new DateTime(2026, 7, 1, 12, 0, 30, DateTimeKind.Utc), history.Entries[1].Timestamp.ToUniversalTime());
        HistoryZoneCountDto zone = Assert.Single(history.Entries[1].Zones);
        Assert.Equal((new Guid(ZoneId), 5), (zone.ZoneId, zone.ParticipantCount));
        AssertValid(HistorySchema, JsonSerializer.SerializeToElement(history, WebJson));
    }

    [Fact]
    public void HistoryPeaks_FromTheApi_MatchesTheContractAndReadsIntoTheDto()
    {
        AssertValid(PeaksSchema, JsonDocument.Parse(PeaksFromApi).RootElement);

        HistoryPeaksDto peaks = JsonSerializer.Deserialize<HistoryPeaksDto>(PeaksFromApi, WebJson)!;

        Assert.Equal(12, peaks.Event!.ParticipantCount);
        Assert.Equal((new Guid(ZoneId), 5), (peaks.Zones[0].ZoneId, peaks.Zones[0].ParticipantCount));
        AssertValid(PeaksSchema, JsonSerializer.SerializeToElement(peaks, WebJson));
    }

    [Fact]
    public void HistoryPeaks_WithoutEntries_ReadsEventAsNull()
    {
        AssertValid(PeaksSchema, JsonDocument.Parse(NoPeaksFromApi).RootElement);

        HistoryPeaksDto peaks = JsonSerializer.Deserialize<HistoryPeaksDto>(NoPeaksFromApi, WebJson)!;

        Assert.Null(peaks.Event);
        Assert.Empty(peaks.Zones);
        AssertValid(PeaksSchema, JsonSerializer.SerializeToElement(peaks, WebJson));
    }

    private static void AssertValid(JsonSchema schema, JsonElement json)
    {
        EvaluationResults result = schema.Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, json.ToString());
    }
}
