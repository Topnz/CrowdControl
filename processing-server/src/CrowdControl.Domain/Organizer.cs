namespace CrowdControl.Domain;

/// <summary>
/// The organizer's account (single tenant: one per installation). Only the hash of the
/// password is stored. Until the organizer has changed the given password, they are reminded to
/// do so (ID-31); nothing is locked meanwhile.
/// </summary>
public class Organizer
{
    /// <summary>The password rule (ID-30); the dashboard's Settings page shows the same number.</summary>
    public const int MinPasswordLength = 10;

    /// <summary>The account's username.</summary>
    public required string Username { get; set; }
    /// <summary>The password's salted hash; the password itself is never stored.</summary>
    public required string PasswordHash { get; set; }
    /// <summary>True until the given password has been changed (ID-31).</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Changes the password (ID-30) and ends the reminder to change the given password (ID-31).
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
