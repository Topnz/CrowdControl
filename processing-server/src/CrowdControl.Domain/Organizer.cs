namespace CrowdControl.Domain;

/// <summary>
/// The organizer's account (single tenant: one per installation). Only the hash of the
/// password is stored, and the organizer must change the password at first login (ID-31).
/// </summary>
public class Organizer
{
    /// The password rule (ID-30); the dashboard's Settings page shows the same number.
    public const int MinPasswordLength = 10;

    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Changes the password (ID-30) and ends the demand to change it at first login (ID-31).
    /// Takes the password itself, not its hash, so the rule is checked here; hashing is done by
    /// <paramref name="hash"/>, so the domain does not depend on how passwords are hashed.
    /// Checking the current password is the caller's job.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The new password is shorter than <see cref="MinPasswordLength"/> (ParamName "newPassword").
    /// </exception>
    public void ChangePassword(string newPassword, Func<string, string> hash)
    {
        ArgumentNullException.ThrowIfNull(hash);
        if (newPassword is null || newPassword.Length < MinPasswordLength)
            throw new ArgumentException($"The password must be at least {MinPasswordLength} characters", nameof(newPassword));

        PasswordHash = hash(newPassword);
        MustChangePassword = false;
    }
}
