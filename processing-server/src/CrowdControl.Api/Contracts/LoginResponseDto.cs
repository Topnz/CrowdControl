using System.ComponentModel.DataAnnotations;

namespace CrowdControl.Api.Contracts;

public class LoginResponseDto
{
    public required string Token { get; set; }
    public required DateTime ExpiresAt { get; set; }
    public required bool MustChangePassword { get; set; }
}
