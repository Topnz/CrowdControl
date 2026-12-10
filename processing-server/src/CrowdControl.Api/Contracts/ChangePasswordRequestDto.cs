using System.ComponentModel.DataAnnotations;
using CrowdControl.Domain;

namespace CrowdControl.Api.Contracts;

/// <summary>
/// Matches contracts/schemas/rest/ChangePasswordRequest.v1.json (ID-30). The attributes repeat
/// the simple rules so the 400 names the field; Organizer.ChangePassword checks the length again.
/// </summary>
public class ChangePasswordRequestDto
{
    /// <summary>The organizer's password now.</summary>
    [Required]
    public required string CurrentPassword { get; set; }

    /// <summary>The new password, at least Organizer.MinPasswordLength characters.</summary>
    [Required]
    [MinLength(Organizer.MinPasswordLength, ErrorMessage = "The password must be at least 10 characters")]
    public required string NewPassword { get; set; }
}
