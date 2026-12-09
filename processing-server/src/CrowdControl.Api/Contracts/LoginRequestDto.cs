using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/LoginRequest.v1.json (ID-19).</summary>
public class LoginRequestDto
{
    [Required]
    public required string Username { get; set; }
    [Required]
    public required string Password { get; set; }
}
