using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// Registers contracts/schemas/shared/common.v1.json in the global schema registry exactly once,
/// so test classes that run in parallel do not register it at the same time. The other schemas
/// refer to it by its $id.
/// </summary>
internal static class ContractSchemas
{
    public const string CommonId = "https://crowdcontrol.dk/schemas/shared/common.v1.json";

    public static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "contracts");

    private static readonly Lazy<JsonSchema> CommonSchema = new Lazy<JsonSchema>(() =>
    {
        JsonSchema common = JsonSchema.FromText(File.ReadAllText(Path.Combine(Folder, "common.v1.json")));
        SchemaRegistry.Global.Register(common);
        return common;
    });

    /// <summary>Makes sure common.v1.json is registered before a schema that refers to it is used.</summary>
    public static void EnsureCommonRegistered()
    {
        _ = CommonSchema.Value;
    }

    /// <summary>A schema for one definition in common.v1.json, e.g. "Event" or "Zone".</summary>
    public static JsonSchema Common(string definition)
    {
        EnsureCommonRegistered();
        return JsonSchema.FromText($$"""{ "$ref": "{{CommonId}}#/$defs/{{definition}}" }""");
    }
}
