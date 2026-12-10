using CrowdControl.Dashboard.Core.Contracts;

namespace CrowdControl.Dashboard.Core.Ports;

/// <summary>The port to sign-in and password changes on the Api (ID-19, ID-30).</summary>
public interface IAuthApi
{
    /// <summary>POST /auth/login (ID-19); null for a wrong username or password.</summary>
    Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// POST /auth/change-password (ID-30) for the signed-in organizer: a new token with
    /// MustChangePassword false. Null if the session is no longer accepted (401; the Api client
    /// then opens Sign In). Throws <see cref="ApiValidationException"/> for a wrong current
    /// password (key "currentPassword") or a new password that breaks the rule ("newPassword").
    /// </summary>
    Task<LoginResponseDto?> ChangePasswordAsync(ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
}
