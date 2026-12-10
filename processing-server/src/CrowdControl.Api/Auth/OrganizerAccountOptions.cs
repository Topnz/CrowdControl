namespace CrowdControl.Api.Auth;

/// <summary>
/// One entry in the configuration list Organizer:Accounts (ID-19). Set in user secrets or the environment,
/// never in appsettings.json or git. Both properties are nullable because the configuration binder leaves a
/// missing value as null; incomplete entries are skipped at startup.
/// </summary>
public class OrganizerAccountOptions
{
    /// <summary>The account's username; null when the entry leaves it out.</summary>
    public string? Username { get; set; }
    /// <summary>
    /// The password the account starts with, which the organizer is reminded to change (ID-31).
    /// </summary>
    public string? InitialPassword { get; set; }
}
