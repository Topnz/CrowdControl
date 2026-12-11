using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Adapters;

/// <summary>
/// Sign-in without the Api, for <c>?feed=fake</c> (ID-19): the username "organizer" with any
/// password gets a token valid for two hours, like the Api's default lifetime. The token is not a
/// JWT; the fake data sources never look at it.
/// After a password change (ID-30) the fake remembers the new password until the page is
/// reloaded: Sign In and the next change then need it, so a wrong current password can be tried.
/// Until then the token says the password must be changed, like a new account's first sign-in
/// (ID-31), so the reminder can be seen without the Api.
/// </summary>
public class FakeAuthApi : IAuthApi
{
    public const string Username = "organizer";

    /// The Api's rule (Organizer.MinPasswordLength in processing-server)
    public const int MinPasswordLength = 10;

    // Null until the password is changed: any password is accepted until then
    private string? _password;

    /// <inheritdoc />
    public Task<LoginResponseDto?> SignInAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Username != Username || !IsCurrentPassword(request.Password))
        {
            return Task.FromResult<LoginResponseDto?>(null);
        }

        return Task.FromResult<LoginResponseDto?>(NewToken());
    }

    /// <inheritdoc />
    public Task<LoginResponseDto?> ChangePasswordAsync(ChangePasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        Dictionary<string, string[]> errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(request.CurrentPassword) || !IsCurrentPassword(request.CurrentPassword))
        {
            errors["currentPassword"] = ["The current password is wrong"];
        }
        else if (request.NewPassword.Length < MinPasswordLength)
        {
            errors["newPassword"] = [$"The password must be at least {MinPasswordLength} characters"];
        }

        if (errors.Count > 0)
        {
            throw new ApiValidationException(errors);
        }

        _password = request.NewPassword;
        return Task.FromResult<LoginResponseDto?>(NewToken());
    }

    private bool IsCurrentPassword(string password) => _password is null || password == _password;

    private LoginResponseDto NewToken() => new LoginResponseDto
    {
        Token = "fake-token",
        ExpiresAt = DateTime.UtcNow.AddHours(2),
        MustChangePassword = _password is null
    };
}
