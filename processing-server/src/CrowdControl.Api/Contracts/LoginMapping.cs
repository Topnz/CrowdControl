using CrowdControl.Application.SignIn;

namespace CrowdControl.Api.Contracts;

/// <summary>Maps a successful sign-in to the DTO the Api returns (ID-19).</summary>
public static class LoginMapping
{
    /// <summary>The token, its expiry and whether the password is still the given one.</summary>
    public static LoginResponseDto ToDto(this SignedIn signedIn)
    {
        return new LoginResponseDto
        {
            Token = signedIn.Token,
            ExpiresAt = signedIn.ExpiresAt,
            MustChangePassword = signedIn.MustChangePassword
        };
    }
}
