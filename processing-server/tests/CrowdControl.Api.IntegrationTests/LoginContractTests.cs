using System.Text.Json;
using CrowdControl.Api.Contracts;
using CrowdControl.Application.SignIn;
using Json.Schema;

namespace CrowdControl.Api.IntegrationTests;

/// <summary>
/// ID-19: LoginRequestDto and LoginResponseDto against contracts/schemas/rest/LoginRequest.v1.json
/// and LoginResponse.v1.json, so a renamed property fails here before it fails in the dashboard.
/// </summary>
public class LoginContractTests
{
    // Same serializer defaults as ASP.NET controllers (camelCase)
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static readonly JsonSchema RequestSchema = ContractSchemas.File("LoginRequest.v1.json");
    private static readonly JsonSchema ResponseSchema = ContractSchemas.File("LoginResponse.v1.json");

    [Fact]
    public void LoginRequest_MatchesContract()
    {
        AssertValid(RequestSchema, new LoginRequestDto { Username = "organizer", Password = "a-password" });
    }

    [Fact]
    public void LoginRequest_EmptyPassword_IsRejectedByTheContractToo()
    {
        Assert.False(RequestSchema.Evaluate(JsonSerializer.SerializeToElement(
            new LoginRequestDto { Username = "organizer", Password = "" }, WebJson)).IsValid);
    }

    [Fact]
    public void LoginResponse_FromSignedIn_MatchesContract()
    {
        SignedIn signedIn = new("header.payload.signature", new DateTime(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc), true);

        AssertValid(ResponseSchema, signedIn.ToDto());
    }

    // ID-30: POST /auth/change-password; its answer is a LoginResponse too
    private static readonly JsonSchema ChangePasswordSchema = ContractSchemas.File("ChangePasswordRequest.v1.json");

    [Fact]
    public void ChangePasswordRequest_MatchesContract()
    {
        AssertValid(ChangePasswordSchema, new ChangePasswordRequestDto { CurrentPassword = "a-password", NewPassword = "a-new-password" });
    }

    [Theory]
    [InlineData("", "a-new-password")]
    [InlineData("a-password", "123456789")]
    public void ChangePasswordRequest_EmptyCurrentOrShortNewPassword_IsRejectedByTheContractToo(string currentPassword, string newPassword)
    {
        Assert.False(ChangePasswordSchema.Evaluate(JsonSerializer.SerializeToElement(
            new ChangePasswordRequestDto { CurrentPassword = currentPassword, NewPassword = newPassword }, WebJson)).IsValid);
    }

    private static void AssertValid<T>(JsonSchema schema, T value)
    {
        JsonElement json = JsonSerializer.SerializeToElement(value, WebJson);
        EvaluationResults result = schema.Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, json.ToString());
    }
}
