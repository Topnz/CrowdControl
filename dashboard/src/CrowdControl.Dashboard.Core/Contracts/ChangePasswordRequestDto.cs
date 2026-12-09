namespace CrowdControl.Dashboard.Core.Contracts;

/// <summary>Matches contracts/schemas/rest/ChangePasswordRequest.v1.json (ID-30).</summary>
public class ChangePasswordRequestDto
{
    public required string CurrentPassword { get; set; }
    public required string NewPassword { get; set; }
}
