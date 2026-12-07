using CrowdControl.Domain;

namespace CrowdControl.Application.SignIn;

public interface IOrganizerRepository
{
    /// Ignores case. Null if there is no such account
    Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct);
}