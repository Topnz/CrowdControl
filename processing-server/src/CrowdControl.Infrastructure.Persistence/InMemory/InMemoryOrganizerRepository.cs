using System.Collections.Concurrent;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// <summary>The organizer accounts in memory, for the Persistence:Mode InMemory and tests.</summary>
/// Kept in memory for the lifetime of the Api; usernames are compared ignoring case.
/// Stores and returns copies, like a database, so a change counts only once UpdateAsync saves it.
public sealed class InMemoryOrganizerRepository : IOrganizerRepository
{
    private readonly ConcurrentDictionary<string, Organizer> _organizers =
        new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct)
    {
        Organizer? stored = _organizers.GetValueOrDefault(username);
        return Task.FromResult(stored is null ? null : Copy(stored));
    }

    /// <inheritdoc />
    public Task AddAsync(Organizer organizer, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!_organizers.TryAdd(organizer.Username, Copy(organizer)))
            throw new InvalidOperationException($"The organizer '{organizer.Username}' already exists.");

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UpdateAsync(Organizer organizer, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!_organizers.TryGetValue(organizer.Username, out Organizer? stored)
            || !_organizers.TryUpdate(organizer.Username, Copy(organizer), stored))
            throw new InvalidOperationException($"The organizer '{organizer.Username}' does not exist.");

        return Task.CompletedTask;
    }

    private static Organizer Copy(Organizer organizer) => new()
    {
        Username = organizer.Username,
        PasswordHash = organizer.PasswordHash,
        MustChangePassword = organizer.MustChangePassword,
    };
}
