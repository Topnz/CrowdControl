using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Sign-in without the Api, for <c>?feed=fake</c> (ID-19): the username "organizer" with any
/// password gets a token valid for two hours, like the Api's default lifetime. The token is not a
/// JWT; the fake data sources never look at it.
/// </summary>
public class FakeAuthApi : IAuthApi
{
    public const string Username = "organizer";

    public Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Username != Username)
        {
            return Task.FromResult<LoginResponseDto?>(null);
        }

        return Task.FromResult<LoginResponseDto?>(new LoginResponseDto
        {
            Token = "fake-token",
            ExpiresAt = DateTime.UtcNow.AddHours(2),
            MustChangePassword = false
        });
    }
}
