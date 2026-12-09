namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/LoginResponse.v1.json (ID-19).</summary>
public class LoginResponseDto
{
    public required string Token { get; set; }
    public required DateTime ExpiresAt { get; set; }
    public required bool MustChangePassword { get; set; }
}
