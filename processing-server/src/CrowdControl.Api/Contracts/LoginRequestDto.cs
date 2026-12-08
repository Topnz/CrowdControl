using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

/// <summary>
/// The body of POST /auth/login (ID-19). Matches contracts/schemas/rest/LoginRequest.v1.json.
/// </summary>
public class LoginRequestDto
{
    // [Required] on a string also rejects "" and whitespace, so no [MinLength(1)] is needed
    [Required]
    public required string Username { get; set; }
    [Required]
    public required string Password { get; set; }
}
