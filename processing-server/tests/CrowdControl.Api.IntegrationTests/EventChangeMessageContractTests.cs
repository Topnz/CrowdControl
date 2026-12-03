using System.Text.Json;
using CrowdControl.Domain;
using CrowdControl.Infrastructure.Messaging;
using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// Checks the body of EventCreated/EventUpdated (ID-23) and EventDeleted (ID-35) on the
/// event-changes exchange against contracts/schemas/rabbitMQ/EventCreated.v1.json,
/// EventUpdated.v1.json and EventDeleted.v1.json, which ingestion-server reads. Fails if a field is renamed or changes type without the contract being updated.
/// </summary>
public class EventChangeMessageContractTests
{
    private static readonly JsonSchema CreatedSchema;
    private static readonly JsonSchema UpdatedSchema;
    private static readonly JsonSchema DeletedSchema;

    static EventChangeMessageContractTests()
    {
        // Both refer to ../shared/common.v1.json, which is resolved through the registry by its $id
        ContractSchemas.EnsureCommonRegistered();
        CreatedSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractSchemas.Folder, "EventCreated.v1.json")));
        UpdatedSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractSchemas.Folder, "EventUpdated.v1.json")));
        DeletedSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractSchemas.Folder, "EventDeleted.v1.json")));
    }

    [Fact]
    public void EventWithZone_MatchesEventCreated()
    {
        AssertValid(CreatedSchema, EventWithZone(), "EventCreated.v1.json");
    }

    [Fact]
    public void EventWithZone_MatchesEventUpdated()
    {
        AssertValid(UpdatedSchema, EventWithZone(), "EventUpdated.v1.json");
    }

    [Fact]
    public void EventWithoutZones_MatchesEventCreated()
    {
        AssertValid(CreatedSchema, NewEvent(), "EventCreated.v1.json");
    }

    // ID-35: only the event's ID, in camelCase, which Java's EventDeletedMessage reads
    [Fact]
    public void DeletedEvent_MatchesEventDeleted()
    {
        Guid eventId = Guid.CreateVersion7();

        JsonElement json = JsonDocument.Parse(EventChangeMessage.SerializeDeleted(eventId)).RootElement;

        AssertValid(DeletedSchema, json, "EventDeleted.v1.json");
        Assert.Equal(eventId, json.GetProperty("eventId").GetGuid());
    }

    // Guards against a schema that accepts anything; EventDeleted has additionalProperties: false
    [Fact]
    public void DeletedMessageWithExtraField_IsRejectedByContract()
    {
        JsonElement json = JsonDocument.Parse("""
            { "eventId": "0193b1e2-7c1a-7000-8000-000000000001", "name": "x" }
            """).RootElement;

        Assert.False(DeletedSchema.Evaluate(json).IsValid, "The contract should only allow eventId");
    }

    // Java reads the times as Instant, which needs an offset ("Z")
    [Fact]
    public void TimesWithoutKind_AreSentAsUtc()
    {
        Event source = NewEvent(DateTimeKind.Unspecified);

        JsonElement json = JsonDocument.Parse(EventChangeMessage.Serialize(source)).RootElement;

        Assert.EndsWith("Z", json.GetProperty("startTime").GetString());
        Assert.EndsWith("Z", json.GetProperty("endTime").GetString());
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void MessageWithoutArea_IsRejectedByContract()
    {
        JsonElement json = JsonDocument.Parse("""
            { "eventId": "0193b1e2-7c1a-7000-8000-000000000001", "name": "x",
              "startTime": "2026-07-01T10:00:00Z", "endTime": "2026-07-01T22:00:00Z",
              "sendIntervalSeconds": 10, "zones": [] }
            """).RootElement;

        Assert.False(CreatedSchema.Evaluate(json).IsValid, "The contract should require area");
    }

    private static Event EventWithZone()
    {
        Event source = NewEvent();
        source.AddZone(new Zone(Guid.CreateVersion7(), "Orange Scene", new Boundary(Triangle()), capacity: 500));
        return source;
    }

    private static Event NewEvent(DateTimeKind kind = DateTimeKind.Utc)
    {
        DateTime start = DateTime.SpecifyKind(new DateTime(2026, 7, 1, 10, 0, 0), kind);
        Event source = new Event("Roskilde", start, start.AddHours(12), 10, new Boundary(Triangle()));
        source.AssignId(Guid.CreateVersion7());
        return source;
    }

    private static List<GeoPoint> Triangle()
    {
        return
        [
            new GeoPoint { Latitude = 55.61, Longitude = 12.08 },
            new GeoPoint { Latitude = 55.61, Longitude = 12.10 },
            new GeoPoint { Latitude = 55.63, Longitude = 12.09 }
        ];
    }

    private static void AssertValid(JsonSchema schema, Event source, string contractName)
    {
        AssertValid(schema, JsonDocument.Parse(EventChangeMessage.Serialize(source)).RootElement, contractName);
    }

    private static void AssertValid(JsonSchema schema, JsonElement json, string contractName)
    {
        EvaluationResults result = schema.Evaluate(json, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List,
            RequireFormatValidation = true
        });

        IEnumerable<string> errors = (result.Details ?? [])
            .Where(detail => detail.Errors != null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));
        Assert.True(result.IsValid, $"The message does not match {contractName}:\n{string.Join("\n", errors)}\n{json}");
    }
}
