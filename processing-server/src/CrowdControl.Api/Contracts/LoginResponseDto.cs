namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/LoginResponse.v1.json (ID-19).</summary>
public class LoginResponseDto
{
    /// <summary>The signed JWT to send as a bearer token.</summary>
    public required string Token { get; set; }
    /// <summary>When the token expires (UTC).</summary>
    public required DateTime ExpiresAt { get; set; }
    /// <summary>True while the organizer still has the given password (ID-31).</summary>
    public required bool MustChangePassword { get; set; }
}
