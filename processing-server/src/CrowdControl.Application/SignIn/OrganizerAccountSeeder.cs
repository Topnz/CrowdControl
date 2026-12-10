using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

/// <summary>
/// Creates the configured organizer accounts that do not exist yet (ID-19). A new account must change
/// its password (ID-31); an existing one is never changed.
/// </summary>
public class OrganizerAccountSeeder(
    IOrganizerRepository organizerRepository,
    IPasswordHasher passwordHasher)
{
    /// <summary>
    /// Creates the accounts whose username is not taken and returns how many were created.
    /// </summary>
    public async Task<int> CreateMissingAsync(
        IEnumerable<InitialAccount> accounts, CancellationToken ct)
    {
        var createdAccountsCount = 0;

        foreach (var account in accounts)
        {
            if (await organizerRepository.GetByUsernameAsync(account.Username,
                    ct) is not null)
                continue;

            Organizer organizer = new()
            {
                Username = account.Username,
                PasswordHash = passwordHasher.Hash(account.InitialPassword),
                MustChangePassword = true
            };
            await organizerRepository.AddAsync(organizer, ct);

            createdAccountsCount++;
        }

        return createdAccountsCount;
    }
}
