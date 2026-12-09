using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public interface IOrganizerRepository
{
    /// Ignores case. Null if there is no such account.
    Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct);

    /// Saves a new account at once, so a later lookup in the same scope finds it.
    Task AddAsync(Organizer organizer, CancellationToken ct);

    /// Saves a changed account (its password hash and MustChangePassword, ID-30), found by its
    /// username as GetByUsernameAsync returned it. Throws InvalidOperationException if it does not exist.
    Task UpdateAsync(Organizer organizer, CancellationToken ct);
}
