namespace CrowdControl.Api.Auth;

/// One entry in the configuration list Organizer:Accounts (ID-19). Set in user
/// secrets or the
/// environment, never in appsettings.json or git. Both properties are nullable
/// because the
/// configuration binder leaves a missing value as null; incomplete entries are
/// skipped at startup.
public class OrganizerAccountOptions
{
    public string? Username { get; set; }
    public string? InitialPassword { get; set; }
}
