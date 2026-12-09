using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.SignIn;

/// <summary>Test fake of IOrganizerRepository: usernames ignore case, like the real repositories.</summary>
internal sealed class FakeOrganizerRepository : IOrganizerRepository
{
    public List<Organizer> Organizers { get; } = [];

    public Task<Organizer?> GetByUsernameAsync(string username, CancellationToken ct) =>
        Task.FromResult(Organizers.FirstOrDefault(organizer =>
            string.Equals(organizer.Username, username, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(Organizer organizer, CancellationToken ct)
    {
        Organizers.Add(organizer);
        return Task.CompletedTask;
    }

    /// The accounts passed to UpdateAsync, in order (ID-30)
    public List<Organizer> Updated { get; } = [];

    public Task UpdateAsync(Organizer organizer, CancellationToken ct)
    {
        Updated.Add(organizer);
        return Task.CompletedTask;
    }
}

/// <summary>A readable stand-in for the real hasher: the hash is "hashed:" + the password.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public int VerifyCount { get; private set; }

    public string Hash(string password) => "hashed:" + password;

    public bool Verify(string hash, string password)
    {
        VerifyCount++;
        return hash == Hash(password);
    }
}

/// <summary>Issues "token-for-{username}", so a test can see who the token was for.</summary>
internal sealed class FakeTokenIssuer : ITokenIssuer
{
    public static readonly DateTime ExpiresAt = new(2026, 12, 9, 18, 0, 0, DateTimeKind.Utc);

    public IssuedToken Issue(Organizer organizer) => new("token-for-" + organizer.Username, ExpiresAt);
}
