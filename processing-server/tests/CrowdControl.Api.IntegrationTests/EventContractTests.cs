using System.Text.Json;
using CrowdControl.Api.Contracts;
using CrowdControl.Domain;
using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// Checks the DTOs of POST /events (ID-13), PUT /events/{eventId} (ID-33), POST /events/{eventId}/zones (ID-25) and
/// PUT /events/{eventId}/zones/{zoneId} (ID-34) against
/// contracts/: the request bodies against schemas/rest/CreateEventRequest.v1.json,
/// EditEventRequest.v1.json, CreateZoneRequest.v1.json and EditZoneRequest.v1.json, and the responses against Event and Zone in
/// schemas/shared/common.v1.json. Fails if a property is renamed or changes type in the DTOs
/// without the contract being updated (or the other way round).
/// </summary>
public class EventContractTests
{
    private static readonly string ContractsFolder = Path.Combine(AppContext.BaseDirectory, "contracts");

    // Same serializer defaults as ASP.NET controllers (camelCase)
    private static readonly JsonSerializerOptions WebJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private static readonly JsonSchema RequestSchema;
    private static readonly JsonSchema EventSchema;
    private static readonly JsonSchema ZoneRequestSchema;
    private static readonly JsonSchema ZoneSchema;
    private static readonly JsonSchema EditRequestSchema;
    private static readonly JsonSchema EditZoneRequestSchema;

    static EventContractTests()
    {
        // CreateEventRequest refers to ../shared/common.v1.json, which is resolved through the
        // registry by its $id, so common.v1.json is registered first (once, see ContractSchemas).
        ContractSchemas.EnsureCommonRegistered();

        RequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "CreateEventRequest.v1.json")));
        EventSchema = ContractSchemas.Common("Event");

        // POST /events/{eventId}/zones (ID-25): the request and the 201 response (Zone)
        ZoneRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "CreateZoneRequest.v1.json")));
        ZoneSchema = ContractSchemas.Common("Zone");

        // PUT /events/{eventId} (ID-33): the request; the 200 response is Event
        EditRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "EditEventRequest.v1.json")));

        // PUT /events/{eventId}/zones/{zoneId} (ID-34): the request; the 200 response is Zone
        EditZoneRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "EditZoneRequest.v1.json")));
    }

    [Fact]
    public void EditZoneRequest_MatchesContract()
    {
        AssertValid(EditZoneRequestSchema, ValidEditZoneRequest(), "EditZoneRequest.v1.json");
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void EditZoneRequestWithTwoPoints_IsRejectedByContract()
    {
        EditZoneRequestDto request = ValidEditZoneRequest();
        request.Area.RemoveAt(2);

        Assert.False(Evaluate(EditZoneRequestSchema, request).IsValid, "The contract should require at least 3 points in area");
    }

    [Fact]
    public void EditZoneRequestWithCapacityZero_IsRejectedByContract()
    {
        EditZoneRequestDto request = ValidEditZoneRequest();
        request.Capacity = 0;

        Assert.False(Evaluate(EditZoneRequestSchema, request).IsValid, "The contract should require a capacity of at least 1");
    }

    private static EditZoneRequestDto ValidEditZoneRequest()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        return new EditZoneRequestDto { Name = request.Name, Area = request.Area, Capacity = 500 };
    }

    [Fact]
    public void EditEventRequest_MatchesContract()
    {
        AssertValid(EditRequestSchema, ValidEditRequest(), "EditEventRequest.v1.json");
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void EditEventRequestWithTwoPoints_IsRejectedByContract()
    {
        EditEventRequestDto request = ValidEditRequest();
        request.Area.RemoveAt(2);

        Assert.False(Evaluate(EditRequestSchema, request).IsValid, "The contract should require at least 3 points in area");
    }

    private static EditEventRequestDto ValidEditRequest()
    {
        CreateEventRequestDto request = ValidRequest();
        return new EditEventRequestDto
        {
            Name = request.Name,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            SendIntervalSeconds = request.SendIntervalSeconds,
            Area = request.Area
        };
    }

    [Fact]
    public void CreateZoneRequest_MatchesContract()
    {
        AssertValid(ZoneRequestSchema, ValidZoneRequest(), "CreateZoneRequest.v1.json");
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void CreateZoneRequestWithTwoPoints_IsRejectedByContract()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        request.Area.RemoveAt(2);

        Assert.False(Evaluate(ZoneRequestSchema, request).IsValid, "The contract should require at least 3 points in area");
    }

    [Fact]
    public void CreateZoneRequestWithEmptyName_IsRejectedByContract()
    {
        CreateZoneRequestDto request = ValidZoneRequest();
        request.Name = "";

        Assert.False(Evaluate(ZoneRequestSchema, request).IsValid, "The contract should reject an empty name");
    }

    // The 201 from POST /events/{eventId}/zones, made by the real mapping from the domain
    [Fact]
    public void CreatedZone_MatchesContract()
    {
        Zone zone = new Zone(Guid.NewGuid(), "Stage A", new Boundary(ValidZoneRequest().Area.Select(point => point.ToDomain())));

        AssertValid(ZoneSchema, zone.ToDto(), "Zone in common.v1.json");
    }

    // GET /events, GET /events/{eventId} and GET /events/active, made by the real mapping: the event's zones
    // are now sent (they were always [] before ID-25)
    [Fact]
    public void MappedEventWithZone_MatchesContract()
    {
        CreateEventRequestDto request = ValidRequest();
        Event mappedEvent = new Event(request.Name, request.StartTime.UtcDateTime, request.EndTime.UtcDateTime,
            request.SendIntervalSeconds, new Boundary(request.Area.Select(point => point.ToDomain())));
        mappedEvent.AssignId(Guid.NewGuid());
        mappedEvent.AddZone(new Zone(Guid.NewGuid(), "Stage A", new Boundary(request.Area.Select(point => point.ToDomain()))));

        EventDto dto = mappedEvent.ToDto();

        Assert.Equal("Stage A", Assert.Single(dto.Zones).Name);
        AssertValid(EventSchema, dto, "Event in common.v1.json");
    }

    private static CreateZoneRequestDto ValidZoneRequest()
    {
        return new CreateZoneRequestDto
        {
            Name = "Stage A",
            Area =
            [
                new GeoPointDto { Latitude = 55.861, Longitude = 9.851 },
                new GeoPointDto { Latitude = 55.864, Longitude = 9.851 },
                new GeoPointDto { Latitude = 55.864, Longitude = 9.855 }
            ]
        };
    }

    [Fact]
    public void CreateEventRequest_MatchesContract()
    {
        AssertValid(RequestSchema, ValidRequest(), "CreateEventRequest.v1.json");
    }

    // The dashboard may send Danish time with an offset instead of "Z"; both are valid date-time
    [Fact]
    public void CreateEventRequestWithOffset_MatchesContractAndConvertsToUtc()
    {
        CreateEventRequestDto request = ValidRequest();
        request.StartTime = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.FromHours(2));

        AssertValid(RequestSchema, request, "CreateEventRequest.v1.json");
        Assert.Equal(new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc), request.StartTime.UtcDateTime);
        Assert.Equal(DateTimeKind.Utc, request.StartTime.UtcDateTime.Kind);
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void CreateEventRequestWithTwoPoints_IsRejectedByContract()
    {
        CreateEventRequestDto request = ValidRequest();
        request.Area.RemoveAt(2);

        Assert.False(Evaluate(RequestSchema, request).IsValid, "The contract should require at least 3 points in area");
    }

    [Fact]
    public void CreateEventRequestWithEmptyName_IsRejectedByContract()
    {
        CreateEventRequestDto request = ValidRequest();
        request.Name = "";

        Assert.False(Evaluate(RequestSchema, request).IsValid, "The contract should reject an empty name");
    }

    [Fact]
    public void EventWithoutZones_MatchesContract()
    {
        CreateEventRequestDto request = ValidRequest();
        EventDto response = new EventDto
        {
            EventId = Guid.NewGuid(),
            Name = request.Name,
            StartTime = request.StartTime.UtcDateTime,
            EndTime = request.EndTime.UtcDateTime,
            SendIntervalSeconds = request.SendIntervalSeconds,
            Area = request.Area,
            Zones = []
        };

        AssertValid(EventSchema, response, "Event in common.v1.json");
    }

    [Fact]
    public void EventWithZone_MatchesContract()
    {
        CreateEventRequestDto request = ValidRequest();
        EventDto response = new EventDto
        {
            EventId = Guid.NewGuid(),
            Name = request.Name,
            StartTime = request.StartTime.UtcDateTime,
            EndTime = request.EndTime.UtcDateTime,
            SendIntervalSeconds = request.SendIntervalSeconds,
            Area = request.Area,
            Zones = [new ZoneDto { ZoneId = Guid.NewGuid(), Name = "Stage A", Area = request.Area }]
        };

        AssertValid(EventSchema, response, "Event in common.v1.json");
    }

    private static CreateEventRequestDto ValidRequest()
    {
        return new CreateEventRequestDto
        {
            Name = "Test-event",
            StartTime = new DateTimeOffset(2026, 7, 1, 10, 0, 0, TimeSpan.Zero),
            EndTime = new DateTimeOffset(2026, 7, 1, 22, 0, 0, TimeSpan.Zero),
            SendIntervalSeconds = 10,
            Area =
            [
                new GeoPointDto { Latitude = 55.860, Longitude = 9.850 },
                new GeoPointDto { Latitude = 55.865, Longitude = 9.850 },
                new GeoPointDto { Latitude = 55.865, Longitude = 9.858 }
            ]
        };
    }

    private static EvaluationResults Evaluate<T>(JsonSchema schema, T dto)
    {
        JsonElement json = JsonSerializer.SerializeToElement(dto, WebJson);

        return schema.Evaluate(json, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List,
            RequireFormatValidation = true
        });
    }

    private static void AssertValid<T>(JsonSchema schema, T dto, string contractName)
    {
        EvaluationResults result = Evaluate(schema, dto);

        IEnumerable<string> errors = (result.Details ?? [])
            .Where(detail => detail.Errors != null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));
        Assert.True(result.IsValid,
            $"{typeof(T).Name} does not match {contractName}:\n{string.Join("\n", errors)}\n{JsonSerializer.Serialize(dto, WebJson)}");
    }
}
