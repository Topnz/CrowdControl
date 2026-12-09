using CrowdControl.Domain;
using CrowdControl.Infrastructure.Persistence.InMemory;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// InMemoryOrganizerRepository.UpdateAsync (ID-30) saves a changed password, and the repository
/// keeps copies like main-db, so a change counts only once it is saved.
/// </summary>
public class InMemoryOrganizerRepositoryTests
{
    private readonly InMemoryOrganizerRepository _organizers = new InMemoryOrganizerRepository();

    [Fact]
    public async Task UpdateAsync_ChangedPassword_IsReturnedByTheNextLookup()
    {
        await _organizers.AddAsync(NewOrganizer(), CancellationToken.None);
        Organizer organizer = (await _organizers.GetByUsernameAsync("organizer", CancellationToken.None))!;
        organizer.ChangePassword("a-new-password", password => $"hash:{password}");

        await _organizers.UpdateAsync(organizer, CancellationToken.None);

        Organizer saved = (await _organizers.GetByUsernameAsync("ORGANIZER", CancellationToken.None))!;
        Assert.Equal("hash:a-new-password", saved.PasswordHash);
        Assert.False(saved.MustChangePassword);
    }

    [Fact]
    public async Task GetByUsernameAsync_ChangedWithoutUpdate_KeepsTheStoredValues()
    {
        await _organizers.AddAsync(NewOrganizer(), CancellationToken.None);
        Organizer organizer = (await _organizers.GetByUsernameAsync("organizer", CancellationToken.None))!;
        organizer.ChangePassword("a-new-password", password => $"hash:{password}");

        Organizer stored = (await _organizers.GetByUsernameAsync("organizer", CancellationToken.None))!;

        Assert.Equal("old-hash", stored.PasswordHash);
        Assert.True(stored.MustChangePassword);
    }

    [Fact]
    public async Task UpdateAsync_UnknownOrganizer_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _organizers.UpdateAsync(NewOrganizer(), CancellationToken.None));
    }

    private static Organizer NewOrganizer() => new()
    {
        Username = "organizer",
        PasswordHash = "old-hash",
        MustChangePassword = true,
    };
}
