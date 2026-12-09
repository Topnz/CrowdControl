using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;


namespace CrowdControl.Dashboard.Adapters;


public class FakeAuthApi : IAuthApi
{
    public Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Username != "organizer")
        {
            return Task.FromResult<LoginResponseDto?>(null);
        }

        return Task.FromResult(new LoginResponseDto{Token = "fake-token", ExpiresAt= DateTime.UtcNow.AddHours(2), MustChangePassword=false});
    }
}
