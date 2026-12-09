using System.Text.Json;
using CrowdControl.Simulator.Contracts;
using CrowdControl.Simulator.Simulation;
using Json.Schema;

namespace CrowdControl.Simulator.Tests;

/// <summary>
/// Checks the simulator's hand-written DTOs against contracts/, like the dashboard and
/// processing-server do with theirs: the REST bodies against their JSON schemas, and the two
/// ingestion bodies against the field lists in ingestion-api.yaml.
/// </summary>
public class ContractTests
{
    private static readonly string ContractsFolder = Path.Combine(AppContext.BaseDirectory, "contracts");

    // HttpClient's PostAsJsonAsync and ReadFromJsonAsync use these defaults (camelCase)
    private static readonly JsonSerializerOptions WebJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private static readonly JsonSchema CreateEventSchema;
    private static readonly JsonSchema CreateZoneSchema;
    private static readonly JsonSchema EventSchema;
    private static readonly JsonSchema LoginRequestSchema;
    private static readonly JsonSchema LoginResponseSchema;

    static ContractTests()
    {
        // The request schemas refer to ../shared/common.v1.json, resolved through the registry by
        // its $id, so common.v1.json is registered first (once: only this class uses the registry)
        JsonSchema common = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "common.v1.json")));
        SchemaRegistry.Global.Register(common);

        CreateEventSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "CreateEventRequest.v1.json")));
        CreateZoneSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "CreateZoneRequest.v1.json")));
        EventSchema = JsonSchema.FromText("""{ "$ref": "https://crowdcontrol.dk/schemas/shared/common.v1.json#/$defs/Event" }""");
        LoginRequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "LoginRequest.v1.json")));
        LoginResponseSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "LoginResponse.v1.json")));
    }

    // ID-19: the simulator signs in before it creates the festival
    [Fact]
    public void LoginRequest_MatchesContract()
    {
        AssertValid(LoginRequestSchema, new LoginRequestDto("organizer", "secret-password"));
    }

    [Fact]
    public void LoginResponse_MatchesContract()
    {
        AssertValid(LoginResponseSchema, new LoginResponseDto("abc", DateTimeOffset.UtcNow.AddHours(2), true));
    }

    [Fact]
    public void CreateEventRequest_ForTheFestival_MatchesContract()
    {
        DateTimeOffset start = DateTimeOffset.UtcNow;
        CreateEventRequestDto request = new CreateEventRequestDto(
            Festival.NameAt(start), start, start.AddHours(2), 10, Festival.Area);

        AssertValid(CreateEventSchema, request);
    }

    [Fact]
    public void CreateZoneRequest_ForEveryStage_MatchesContract()
    {
        Assert.All(Festival.Stages, stage => AssertValid(CreateZoneSchema,
            new CreateZoneRequestDto(stage.Name, stage.Area, Festival.CapacityFor(stage.CapacityShare, 200))));
    }

    // Guards against a schema that accepts anything, e.g. a $ref that resolves to nothing
    [Fact]
    public void CreateZoneRequestWithTwoCorners_IsRejectedByContract()
    {
        CreateZoneRequestDto request = new CreateZoneRequestDto("Teltet", Festival.Area.Take(2).ToList());

        Assert.False(CreateZoneSchema.Evaluate(JsonSerializer.SerializeToElement(request, WebJson)).IsValid);
    }

    // What the simulator reads from POST /events and GET /events/{eventId}
    [Fact]
    public void EventDto_MatchesContract()
    {
        EventDto festival = new EventDto(Guid.NewGuid(), "Simuleret festival", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddHours(2), 10, Festival.Area,
            Festival.Stages.Select(stage => new ZoneDto(Guid.NewGuid(), stage.Name, stage.Area)).ToList());

        AssertValid(EventSchema, festival);
    }

    [Fact]
    public void PositionRequest_HasTheFieldsOfTheContract()
    {
        (List<string> properties, List<string> required) = OpenApiFields("PositionRequest");
        PositionRequestDto position = new PositionRequestDto(Guid.NewGuid(), Guid.NewGuid(), 56.03, 9.94, 12, DateTimeOffset.UtcNow);

        List<string> sent = JsonFieldNames(position);

        // additionalProperties is false, and every field is required
        Assert.Equal(properties.Order(), sent.Order());
        Assert.Equal(required.Order(), sent.Order());
    }

    [Fact]
    public void EventInfo_HasTheFieldsOfTheContract()
    {
        (List<string> properties, _) = OpenApiFields("EventInfo");
        EventInfoDto info = new EventInfoDto(Guid.NewGuid(), "x", "2026-12-03T12:00:00Z", "2026-12-03T14:00:00Z", 10);

        Assert.Equal(properties.Order(), JsonFieldNames(info).Order());
    }

    private static void AssertValid<T>(JsonSchema schema, T value)
    {
        EvaluationResults result = schema.Evaluate(JsonSerializer.SerializeToElement(value, WebJson),
            new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, string.Join("; ", (result.Details ?? [])
            .Where(detail => detail.Errors is not null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"))));
    }

    private static List<string> JsonFieldNames<T>(T value) =>
        JsonSerializer.SerializeToElement(value, WebJson).EnumerateObject().Select(property => property.Name).ToList();

    /// <summary>
    /// The property names and the required list of a schema under components/schemas in
    /// ingestion-api.yaml. Reads the file's own layout (two spaces per level), which is enough for
    /// this one file and needs no YAML package.
    /// </summary>
    private static (List<string> Properties, List<string> Required) OpenApiFields(string schemaName)
    {
        string[] lines = File.ReadAllLines(Path.Combine(ContractsFolder, "ingestion-api.yaml"));
        int start = Array.FindIndex(lines, line => line == $"    {schemaName}:");
        Assert.True(start >= 0, $"{schemaName} not found in ingestion-api.yaml");

        List<string> properties = [];
        List<string> required = [];
        bool inProperties = false;
        foreach (string line in lines.Skip(start + 1).TakeWhile(line => line.Length == 0 || line.StartsWith("     ")))
        {
            if (line.StartsWith("      ") && !line.StartsWith("       "))
            {
                // A key of the schema itself: properties, required, …
                string key = line.Trim();
                inProperties = key == "properties:";
                if (key.StartsWith("required:"))
                {
                    required = key["required:".Length..].Trim().Trim('[', ']')
                        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
                }
            }
            else if (inProperties && line.StartsWith("        ") && !line.StartsWith("         ") && line.TrimEnd().EndsWith(':'))
            {
                properties.Add(line.Trim().TrimEnd(':'));
            }
        }
        Assert.NotEmpty(properties);
        return (properties, required);
    }
}
