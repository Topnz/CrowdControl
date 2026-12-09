using CrowdControl.Application.SignIn;
using CrowdControl.Domain;

namespace CrowdControl.Application.Tests.SignIn;

/// <summary>ID-19: SignInService gives a token only for the right username and password.</summary>
public class SignInServiceTests
{
    private readonly FakeOrganizerRepository _organizers = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly SignInService _service;

    public SignInServiceTests()
    {
        _organizers.Organizers.Add(new Organizer
        {
            Username = "organizer",
            PasswordHash = _hasher.Hash("right-password"),
            MustChangePassword = true,
        });
        _service = new SignInService(_organizers, _hasher, new FakeTokenIssuer());
    }

    [Fact]
    public async Task SignIn_RightPassword_GivesTheTokenAndMustChangePassword()
    {
        SignedIn? signedIn = await _service.SignInAsync("organizer", "right-password", CancellationToken.None);

        Assert.NotNull(signedIn);
        Assert.Equal("token-for-organizer", signedIn.Token);
        Assert.Equal(FakeTokenIssuer.ExpiresAt, signedIn.ExpiresAt);
        Assert.True(signedIn.MustChangePassword);
    }

    [Fact]
    public async Task SignIn_UsernameInOtherCase_SignsIn()
    {
        Assert.NotNull(await _service.SignInAsync("ORGANIZER", "right-password", CancellationToken.None));
    }

    [Fact]
    public async Task SignIn_WrongPassword_GivesNull()
    {
        Assert.Null(await _service.SignInAsync("organizer", "wrong-password", CancellationToken.None));
    }

    [Fact]
    public async Task SignIn_PasswordInOtherCase_GivesNull()
    {
        Assert.Null(await _service.SignInAsync("organizer", "RIGHT-PASSWORD", CancellationToken.None));
    }

    // An unknown username still verifies a password, so it takes as long as a wrong password and
    // the answer time does not reveal which usernames exist
    [Fact]
    public async Task SignIn_UnknownUsername_GivesNullAndStillVerifiesAPassword()
    {
        SignedIn? signedIn = await _service.SignInAsync("nobody", "right-password", CancellationToken.None);

        Assert.Null(signedIn);
        Assert.Equal(1, _hasher.VerifyCount);
    }
}
