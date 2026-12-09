using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.SignIn;

/// <summary>
/// ID-30: ChangePasswordService changes the password only with the right current password, saves
/// it, and gives a new token with MustChangePassword = false (ID-31).
/// </summary>
public class ChangePasswordServiceTests
{
    private readonly FakeOrganizerRepository _organizers = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly ChangePasswordService _service;

    public ChangePasswordServiceTests()
    {
        _organizers.Organizers.Add(new Organizer
        {
            Username = "organizer",
            PasswordHash = _hasher.Hash("right-password"),
            MustChangePassword = true,
        });
        _service = new ChangePasswordService(_organizers, _hasher, new FakeTokenIssuer());
    }

    [Fact]
    public async Task ChangePassword_RightCurrentPassword_SavesTheNewHash()
    {
        await _service.ChangePasswordAsync("organizer", "right-password", "a-new-password", CancellationToken.None);

        Organizer saved = Assert.Single(_organizers.Updated);
        Assert.Equal("hashed:a-new-password", saved.PasswordHash);
        Assert.False(saved.MustChangePassword);
    }

    [Fact]
    public async Task ChangePassword_RightCurrentPassword_GivesANewTokenWithoutMustChangePassword()
    {
        SignedIn? signedIn = await _service.ChangePasswordAsync("organizer", "right-password", "a-new-password", CancellationToken.None);

        Assert.NotNull(signedIn);
        Assert.Equal("token-for-organizer", signedIn.Token);
        Assert.Equal(FakeTokenIssuer.ExpiresAt, signedIn.ExpiresAt);
        Assert.False(signedIn.MustChangePassword);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_GivesNullAndSavesNothing()
    {
        SignedIn? signedIn = await _service.ChangePasswordAsync("organizer", "wrong-password", "a-new-password", CancellationToken.None);

        Assert.Null(signedIn);
        Assert.Empty(_organizers.Updated);
    }

    [Fact]
    public async Task ChangePassword_UnknownOrganizer_GivesNullAndSavesNothing()
    {
        SignedIn? signedIn = await _service.ChangePasswordAsync("someone-else", "right-password", "a-new-password", CancellationToken.None);

        Assert.Null(signedIn);
        Assert.Empty(_organizers.Updated);
    }

    [Fact]
    public async Task ChangePassword_TooShortNewPassword_ThrowsAndSavesNothing()
    {
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _service.ChangePasswordAsync("organizer", "right-password", "short", CancellationToken.None));

        Assert.Equal("newPassword", exception.ParamName);
        Assert.Empty(_organizers.Updated);
    }
}
