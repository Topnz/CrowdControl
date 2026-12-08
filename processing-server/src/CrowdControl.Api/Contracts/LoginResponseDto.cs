namespace CrowdControl.Api.Contracts;

/// <summary>
/// The answer to POST /auth/login (ID-19). Matches contracts/schemas/rest/LoginResponse.v1.json.
/// </summary>
public class LoginResponseDto
{
    // A JWT; the dashboard sends it as Authorization: Bearer <token>, and to the hub as access_token
    public required string Token { get; set; }
    // UTC, the same moment as the token's exp claim
    public required DateTime ExpiresAt { get; set; }
    // True until the first password change (ID-31)
    public required bool MustChangePassword { get; set; }
}
