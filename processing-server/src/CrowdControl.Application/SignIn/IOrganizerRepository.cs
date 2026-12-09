using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public interface IOrganizerRepository
{
    /// Ignores case. Null if there is no such account.
    Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct);

    /// Saves a new account at once, so a later lookup in the same scope finds it.
    Task AddAsync(Organizer organizer, CancellationToken ct);
}
