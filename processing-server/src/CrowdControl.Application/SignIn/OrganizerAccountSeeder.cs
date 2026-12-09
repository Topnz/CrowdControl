using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public class OrganizerAccountSeeder(
    IOrganizerRepository organizerRepository,
    IPasswordHasher passwordHasher)
{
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
