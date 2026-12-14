using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.SignIn;

/// <summary>ID-19: the configured accounts are created once, hashed, and must change their password.</summary>
public class OrganizerAccountSeederTests
{
    private readonly FakeOrganizerRepository _organizers = new();
    private readonly FakePasswordHasher _hasher = new();

    [Fact]
    public async Task CreateMissing_NoAccountsConfigured_CreatesNothing()
    {
        int created = await Seeder().CreateMissingAsync([], CancellationToken.None);

        Assert.Equal(0, created);
        Assert.Empty(_organizers.Organizers);
    }

    [Fact]
    public async Task CreateMissing_NewAccount_IsSavedHashedAndMustChangePassword()
    {
        int created = await Seeder().CreateMissingAsync([new InitialAccount("organizer", "initial-password")], CancellationToken.None);

        Assert.Equal(1, created);
        Organizer organizer = Assert.Single(_organizers.Organizers);
        Assert.Equal("organizer", organizer.Username);
        Assert.Equal(_hasher.Hash("initial-password"), organizer.PasswordHash);
        Assert.NotEqual("initial-password", organizer.PasswordHash);
        Assert.True(organizer.MustChangePassword);
    }

    // The organizer may have changed the password, so a configured account that exists is left alone
    [Fact]
    public async Task CreateMissing_ExistingAccount_IsNotChanged()
    {
        Organizer existing = new() { Username = "organizer", PasswordHash = "changed", MustChangePassword = false };
        _organizers.Organizers.Add(existing);

        int created = await Seeder().CreateMissingAsync([new InitialAccount("Organizer", "initial-password")], CancellationToken.None);

        Assert.Equal(0, created);
        Assert.Same(existing, Assert.Single(_organizers.Organizers));
        Assert.Equal("changed", existing.PasswordHash);
        Assert.False(existing.MustChangePassword);
    }

    [Fact]
    public async Task CreateMissing_TwoAccounts_CreatesBoth()
    {
        int created = await Seeder().CreateMissingAsync(
            [new InitialAccount("organizer", "one-password"), new InitialAccount("test-organizer", "two-password")],
            CancellationToken.None);

        Assert.Equal(2, created);
        Assert.Equal(["organizer", "test-organizer"], _organizers.Organizers.Select(organizer => organizer.Username));
    }

    private OrganizerAccountSeeder Seeder() => new(_organizers, _hasher);
}
