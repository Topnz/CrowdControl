using System.Collections.Concurrent;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Infrastructure.Persistence.InMemory;

/// Kept in memory for the lifetime of the Api; usernames are compared ignoring case.
public sealed class InMemoryOrganizerRepository : IOrganizerRepository
{
    private readonly ConcurrentDictionary<string, Organizer> _organizers =
        new(StringComparer.OrdinalIgnoreCase);

    public Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct)
    {
        return Task.FromResult(_organizers.GetValueOrDefault(username));
    }

    public Task AddAsync(Organizer organizer, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!_organizers.TryAdd(organizer.Username, organizer))
            throw new InvalidOperationException($"The organizer '{organizer.Username}' already exists.");

        return Task.CompletedTask;
    }
}
