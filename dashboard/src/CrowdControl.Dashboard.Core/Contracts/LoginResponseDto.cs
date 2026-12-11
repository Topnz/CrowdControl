namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The answer to a sign-in or a password change. Matches contracts/schemas/rest/LoginResponse.v1.json.
/// </summary>
public class LoginResponseDto
{
    /// <summary>The token to send in Authorization and to the hub.</summary>
    public required string Token { get; set; }
    /// <summary>When the token expires (UTC).</summary>
    public required DateTime ExpiresAt { get; set; }
    /// <summary>True while the given password has not been changed (ID-31).</summary>
    public required bool MustChangePassword { get; set; }
}