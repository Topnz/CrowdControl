using CrowdControl.Application.SignIn;

namespace CrowdControl.Api.Auth;

/// <summary>Creates the organizer accounts listed in configuration at startup (ID-19).</summary>
public static class OrganizerAccountStartup
{
    /// <summary>The configuration list the accounts are read from.</summary>
    public const string Section = "Organizer:Accounts";

    /// <summary>
    /// Creates the configured accounts that do not exist yet. Existing accounts are never changed, since the
    /// organizer may have changed the password. Logs usernames, never passwords.
    /// </summary>
    public static async Task CreateMissingAccountsAsync(WebApplication app,
        CancellationToken ct)
    {
        var configured =
            app.Configuration.GetSection(Section)
                .Get<List<OrganizerAccountOptions>>() ?? [];
        if (configured.Count == 0)
        {
            app.Logger.LogWarning(
                "No organizer accounts configured; set {Section} in user secrets",
                Section);
            return;
        }

        List<InitialAccount> accounts = [];
        for (var i = 0; i < configured.Count; i++)
        {
            var entry = configured[i];
            if (string.IsNullOrWhiteSpace(entry.Username) ||
                string.IsNullOrEmpty(entry.InitialPassword))
            {
                app.Logger.LogWarning(
                    "{Section}:{Index} is skipped: Username and InitialPassword are both required",
                    Section, i);
                continue;
            }

            accounts.Add(new InitialAccount(entry.Username.Trim(),
                entry.InitialPassword));
        }

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider
            .GetRequiredService<OrganizerAccountSeeder>();
        var created = await seeder.CreateMissingAsync(accounts, ct);

        app.Logger.LogInformation(
            "Created {Created} organizer accounts ({Configured} configured: {Usernames})",
            created, accounts.Count,
            string.Join(", ", accounts.Select(a => a.Username)));
    }
}
