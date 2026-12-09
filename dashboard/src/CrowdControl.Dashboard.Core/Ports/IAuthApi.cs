using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;


public interface IAuthApi
{
    Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
}