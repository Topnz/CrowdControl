using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

/// <summary>Matches contracts/schemas/rest/LoginRequest.v1.json (ID-19).</summary>
public class LoginRequestDto
{
    /// <summary>The organizer's username; case is ignored.</summary>
    [Required]
    public required string Username { get; set; }
    /// <summary>The organizer's password.</summary>
    [Required]
    public required string Password { get; set; }
}
