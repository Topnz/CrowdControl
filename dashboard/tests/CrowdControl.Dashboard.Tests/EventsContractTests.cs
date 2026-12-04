using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using Json.Schema;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Checks the dashboard's copy of the event and zone DTOs (ID-25) against contracts/:
/// CreateZoneRequestDto against schemas/rest/CreateZoneRequest.v1.json, EditEventRequestDto (ID-33)
/// against schemas/rest/EditEventRequest.v1.json, and EventDto/ZoneDto
/// against Event and Zone in schemas/shared/common.v1.json. processing-server has the same tests
/// for its own DTOs, so both sides are tested against the same contract.
/// </summary>
public class EventsContractTests
{
    private static readonly string ContractsFolder = Path.Combine(AppContext.BaseDirectory, "contracts");

    // camelCase like the JSON the Api sends and reads
    private static readonly JsonSerializerOptions WebJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private static readonly JsonSchema ZoneRequestSchema;
    private static readonly JsonSchema EventSchema;
    private static readonly JsonSchema ZoneSchema;
    private static readonly JsonSchema EditRequestSchema;

    // An event with one zone, as GET /events/{eventId} returns it
    private const string EventFromApi =
        "{\"eventId\":\"0193a5c4-7b2e-7c1a-9f00-000000000001\",\"name\":\"Roskilde\","
        + "\"startTime\":\"2026-12-01T10:00:00Z\",\"endTime\":\"2026-12-03T22:00:00Z\",\"sendIntervalSeconds\":10,"
        + "\"area\":[{\"longitude\":12.07,\"latitude\":55.615},{\"longitude\":12.07,\"latitude\":55.62},{\"longitude\":12.085,\"latitude\":55.62}],"
        + "\"zones\":[{\"zoneId\":\"0193a5c4-7b2e-7c1a-9f00-000000000002\",\"name\":\"Orange Scene\","
        + "\"area\":[{\"longitude\":12.072,\"latitude\":55.616},{\"longitude\":12.072,\"latitude\":55.618},{\"longitude\":12.076,\"latitude\":55.618}]}]}";

    static EventsContractTests()
    {
        // CreateZoneRequest refers to ../shared/common.v1.json, which is resolved through the
        // registry by its $id, so common.v1.json is registered first
        JsonSchema common = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "common.v1.json")));
        SchemaRegistry.Global.Register(common);

        ZoneRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "CreateZoneRequest.v1.json")));
        EventSchema = JsonSchema.FromText("""{ "$ref": "https://crowdcontrol.dk/schemas/shared/common.v1.json#/$defs/Event" }""");
        ZoneSchema = JsonSchema.FromText("""{ "$ref": "https://crowdcontrol.dk/schemas/shared/common.v1.json#/$defs/Zone" }""");
        EditRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "EditEventRequest.v1.json")));
    }

    // PUT /events/{eventId} (ID-33), as EventEditor.razor sends it through IEventsApi.EditEventAsync
    [Fact]
    public void EditEventRequest_MatchesContract()
    {
        EditEventRequestDto request = new EditEventRequestDto
        {
            Name = "Roskilde",
            StartTime = new DateTimeOffset(2026, 12, 1, 11, 0, 0, TimeSpan.FromHours(1)),
            EndTime = new DateTimeOffset(2026, 12, 3, 22, 0, 0, TimeSpan.Zero),
            SendIntervalSeconds = 10,
            Area = ValidZoneRequest().Area
        };

        AssertValid(EditRequestSchema, JsonSerializer.SerializeToElement(request, WebJson), "EditEventRequest.v1.json");
    }

    [Fact]
    public void CreateZoneRequest_MatchesContract()
    {
        AssertValid(ZoneRequestSchema, JsonSerializer.SerializeToElement(ValidZoneRequest(), WebJson), "CreateZoneRequest.v1.json");
    }

    [Fact]
    public void CreateZoneRequestWithCapacity_MatchesContract()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        request.Capacity = 500;

        AssertValid(ZoneRequestSchema, JsonSerializer.SerializeToElement(request, WebJson), "CreateZoneRequest.v1.json");
    }

    [Fact]
    public void CreateZoneRequestWithCapacityZero_IsRejectedByContract()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        request.Capacity = 0;

        Assert.False(Evaluate(ZoneRequestSchema, JsonSerializer.SerializeToElement(request, WebJson)).IsValid);
    }

    [Fact]
    public void ZoneDtoWithCapacity_MatchesContract()
    {
        ZoneDto zone = new ZoneDto { ZoneId = Guid.NewGuid(), Name = "Hall A", Area = ValidZoneRequest().Area, Capacity = 500 };

        AssertValid(ZoneSchema, JsonSerializer.SerializeToElement(zone, WebJson), "Zone in common.v1.json");
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void CreateZoneRequestWithTwoPoints_IsRejectedByContract()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        request.Area.RemoveAt(2);

        Assert.False(Evaluate(ZoneRequestSchema, JsonSerializer.SerializeToElement(request, WebJson)).IsValid);
    }

    [Fact]
    public void ReadsEventThatMatchesContract()
    {
        AssertValid(EventSchema, JsonDocument.Parse(EventFromApi).RootElement, "Event in common.v1.json");

        EventDto readEvent = JsonSerializer.Deserialize<EventDto>(EventFromApi, WebJson)!;

        Assert.Equal("Roskilde", readEvent.Name);
        Assert.Equal(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc), readEvent.StartTime);
        Assert.Equal(3, readEvent.Area.Count);
        ZoneDto zone = Assert.Single(readEvent.Zones);
        Assert.Equal("Orange Scene", zone.Name);
        Assert.Equal(55.616, zone.Area[0].Latitude);
    }

    // Deserializing alone would silently ignore a renamed property, so the DTOs are also
    // serialized and validated: a property that is not in the contract makes this fail
    [Fact]
    public void EventDto_MatchesContract()
    {
        EventDto readEvent = JsonSerializer.Deserialize<EventDto>(EventFromApi, WebJson)!;

        AssertValid(EventSchema, JsonSerializer.SerializeToElement(readEvent, WebJson), "Event in common.v1.json");
        AssertValid(ZoneSchema, JsonSerializer.SerializeToElement(readEvent.Zones[0], WebJson), "Zone in common.v1.json");
    }

    private static CreateZoneRequestDto ValidZoneRequest()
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

    private static EvaluationResults Evaluate(JsonSchema schema, JsonElement json)
    {
        return schema.Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });
    }

    private static void AssertValid(JsonSchema schema, JsonElement json, string contractName)
    {
        EvaluationResults result = Evaluate(schema, json);

        IEnumerable<string> errors = (result.Details ?? [])
            .Where(detail => detail.Errors != null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));
        Assert.True(result.IsValid, $"Does not match {contractName}:\n{string.Join("\n", errors)}\n{json}");
    }
}
