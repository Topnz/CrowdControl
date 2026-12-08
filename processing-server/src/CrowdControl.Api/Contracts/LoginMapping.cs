using CrowdControl.Application.SignIn;

namespace CrowdControl.Api.Contracts;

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
