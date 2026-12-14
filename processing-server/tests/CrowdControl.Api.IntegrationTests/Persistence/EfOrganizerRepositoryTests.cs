using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.Database;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary><see cref="EfOrganizerRepository"/> against a real PostgreSQL (ID-19, ID-31).</summary>
[Collection(PostgresCollection.Name)]
public sealed class EfOrganizerRepositoryTests(PostgresFixture postgres) : IAsyncLifetime
{
    public Task InitializeAsync() => postgres.ClearAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetByUsernameAsync_NoOrganizers_IsNull()
    {
        Assert.Null(await Repository().GetByUsernameAsync("organizer", CancellationToken.None));
    }

    // Sign in ignores the case of the username (ID-19)
    [Fact]
    public async Task GetByUsernameAsync_AddedOrganizer_IsFoundIgnoringCase()
    {
        await Repository().AddAsync(NewOrganizer("organizer"), CancellationToken.None);

        Organizer? found = await Repository().GetByUsernameAsync("ORGANIZER", CancellationToken.None);

        Assert.Equal(("organizer", "hash", true), (found!.Username, found.PasswordHash, found.MustChangePassword));
    }

    [Fact]
    public async Task UpdateAsync_ChangedPassword_IsStored()
    {
        await Repository().AddAsync(NewOrganizer("organizer"), CancellationToken.None);
        Organizer changed = new() { Username = "organizer", PasswordHash = "new-hash", MustChangePassword = false };

        await Repository().UpdateAsync(changed, CancellationToken.None);

        Organizer? found = await Repository().GetByUsernameAsync("organizer", CancellationToken.None);
        Assert.Equal(("new-hash", false), (found!.PasswordHash, found.MustChangePassword));
    }

    [Fact]
    public async Task UpdateAsync_UnknownOrganizer_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Repository().UpdateAsync(NewOrganizer("nobody"), CancellationToken.None));
    }

    // The username is the key, so the same account cannot be added twice
    [Fact]
    public async Task AddAsync_SameUsernameTwice_IsRejectedByTheKey()
    {
        await Repository().AddAsync(NewOrganizer("organizer"), CancellationToken.None);

        await Assert.ThrowsAnyAsync<Exception>(
            () => Repository().AddAsync(NewOrganizer("organizer"), CancellationToken.None));
    }

    private EfOrganizerRepository Repository() => new(postgres.CreateContext());

    private static Organizer NewOrganizer(string username) =>
        new() { Username = username, PasswordHash = "hash", MustChangePassword = true };
}
