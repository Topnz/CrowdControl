using CrowdControl.Application.SignIn;

namespace CrowdControl.Api.Contracts;

/// <summary>
/// Maps the result of SignInService to the response of POST /auth/login (ID-19).
/// </summary>
public static class LoginMapping
{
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
