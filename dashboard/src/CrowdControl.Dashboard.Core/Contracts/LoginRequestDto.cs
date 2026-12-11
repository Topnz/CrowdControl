namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>
/// The body of POST /auth/login (ID-19). Matches contracts/schemas/rest/LoginRequest.v1.json.
/// </summary>
public class LoginRequestDto
{
    /// <summary>The organizer's username.</summary>
    public required string Username { get; set; }
    /// <summary>The organizer's password.</summary>
    public required string Password { get; set; }
}