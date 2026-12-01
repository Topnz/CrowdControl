namespace CrowdControl.Domain;

/// <summary>
/// The organizer's account (single tenant: one per installation). Only the hash of the
/// password is stored, and the organizer must change the password at first login (ID-30).
/// </summary>
public class Organizer
{
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public bool MustChangePassword { get; set; }
}
