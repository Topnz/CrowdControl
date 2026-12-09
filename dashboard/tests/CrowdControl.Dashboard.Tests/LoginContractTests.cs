using System.Text.Json;
using CrowdControl.Dashboard.Core.Contracts;
using Json.Schema;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// The dashboard's copy of the login DTOs (ID-19) against contracts/schemas/rest/LoginRequest.v1.json
/// and LoginResponse.v1.json. processing-server tests its own copy against the same files.
/// </summary>
public class LoginContractTests
{
    private static readonly string ContractsFolder = Path.Combine(AppContext.BaseDirectory, "contracts");
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly JsonSchema RequestSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "LoginRequest.v1.json")));
    private static readonly JsonSchema ResponseSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "LoginResponse.v1.json")));

    [Fact]
    public void LoginRequest_MatchesContract()
    {
        LoginRequestDto request = new() { Username = "organizer", Password = "secret-password" };

        AssertValid(RequestSchema, JsonSerializer.SerializeToElement(request, WebJson));
    }

    [Fact]
    public void LoginRequest_EmptyPassword_IsRejectedByContract()
    {
        LoginRequestDto request = new() { Username = "organizer", Password = "" };

        Assert.False(Evaluate(RequestSchema, JsonSerializer.SerializeToElement(request, WebJson)).IsValid);
    }

    // The dashboard reads the Api's answer, so the example must be valid and read into the DTO
    [Fact]
    public void LoginResponse_FromApi_MatchesContractAndIsRead()
    {
        const string fromApi = """{"token":"abc","expiresAt":"2026-12-09T14:00:00Z","mustChangePassword":true}""";

        AssertValid(ResponseSchema, JsonDocument.Parse(fromApi).RootElement);
        LoginResponseDto response = JsonSerializer.Deserialize<LoginResponseDto>(fromApi, WebJson)!;
        Assert.Equal("abc", response.Token);
        Assert.True(response.MustChangePassword);
    }

    [Fact]
    public void LoginResponseDto_MatchesContract()
    {
        LoginResponseDto response = new() { Token = "abc", ExpiresAt = new DateTime(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc), MustChangePassword = false };

        AssertValid(ResponseSchema, JsonSerializer.SerializeToElement(response, WebJson));
    }

    // ID-30: POST /auth/change-password (its answer is a LoginResponse too)
    private static readonly JsonSchema ChangePasswordSchema = JsonSchema.FromText(File.ReadAllText(Path.Combine(ContractsFolder, "ChangePasswordRequest.v1.json")));

    [Fact]
    public void ChangePasswordRequest_MatchesContract()
    {
        ChangePasswordRequestDto request = new() { CurrentPassword = "secret-password", NewPassword = "a-new-password" };

        AssertValid(ChangePasswordSchema, JsonSerializer.SerializeToElement(request, WebJson));
    }

    [Fact]
    public void ChangePasswordRequest_ShortNewPassword_IsRejectedByContract()
    {
        ChangePasswordRequestDto request = new() { CurrentPassword = "secret-password", NewPassword = "123456789" };

        Assert.False(Evaluate(ChangePasswordSchema, JsonSerializer.SerializeToElement(request, WebJson)).IsValid);
    }

    private static EvaluationResults Evaluate(JsonSchema schema, JsonElement json) =>
        schema.Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });

    private static void AssertValid(JsonSchema schema, JsonElement json)
    {
        EvaluationResults result = Evaluate(schema, json);
        IEnumerable<string> errors = (result.Details ?? [])
            .Where(detail => detail.Errors != null)
            .SelectMany(detail => detail.Errors!.Select(error => $"{detail.InstanceLocation}: {error.Value}"));
        Assert.True(result.IsValid, $"Does not match the contract:\n{string.Join("\n", errors)}\n{json}");
    }
}
