namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>Matches contracts/schemas/rest/ChangePasswordRequest.v1.json (ID-30).</summary>
public class ChangePasswordRequestDto
{
    /// <summary>The organizer's current password.</summary>
    public required string CurrentPassword { get; set; }
    /// <summary>The new password; at least 10 characters (ID-30).</summary>
    public required string NewPassword { get; set; }
}
