using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

/// <summary>The port to where organizer accounts are stored (main-db, or in memory).</summary>
public interface IOrganizerRepository
{
    /// <summary>The account with that username, ignoring case; null if there is none.</summary>
    Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct);

    /// <summary>Saves a new account at once, so a later lookup in the same scope finds it.</summary>
    Task AddAsync(Organizer organizer, CancellationToken ct);

    /// <summary>
    /// Saves a changed account (its password hash and MustChangePassword, ID-30), found by its username
    /// as GetByUsernameAsync returned it. Throws InvalidOperationException if it does not exist.
    /// </summary>
    Task UpdateAsync(Organizer organizer, CancellationToken ct);
}
