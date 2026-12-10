using CrowdControl.Api.Contracts;
using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CrowdControl.Api.Controllers;

/// <summary>
/// POST /auth/login (ID-19) gives the dashboard a JWT; 401 for a wrong username or password.
/// POST /auth/change-password (ID-30) needs a token and gives a new one; a wrong current password
/// is a 400 keyed currentPassword, because the dashboard treats a 401 as an expired session.
/// </summary>
[ApiController]
[Route("auth")]
public class AuthController(SignInService signInService, ChangePasswordService changePasswordService) : ControllerBase
{
    /// <summary>
    /// POST /auth/login (ID-19): 200 with a token, 401 "Wrong username or password" for both a wrong
    /// username and a wrong password, 400 for an empty field. Open without a token.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto loginRequestDto, CancellationToken ct)
    {
        SignedIn? signedIn = await signInService.SignInAsync(loginRequestDto.Username, loginRequestDto.Password, ct);
        // Same answer for both, so it does not reveal which usernames exist
        if (signedIn is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Wrong username or password");
        }

        return Ok(signedIn.ToDto());
    }

    // Not [AllowAnonymous]: the fallback policy demands a token, and its sub is the organizer
    /// <summary>
    /// POST /auth/change-password (ID-30): 200 with a new token whose MustChangePassword is false, 400
    /// keyed by currentPassword (wrong) or newPassword (too short), 401 without a token.
    /// </summary>
    [HttpPost("change-password")]
    public async Task<ActionResult<LoginResponseDto>> ChangePassword(ChangePasswordRequestDto request, CancellationToken ct)
    {
        string? username = User.Identity?.Name;
        if (username is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Not signed in");
        }

        ModelStateDictionary errors = new ModelStateDictionary();
        try
        {
            SignedIn? signedIn = await changePasswordService.ChangePasswordAsync(username, request.CurrentPassword, request.NewPassword, ct);
            if (signedIn is not null)
            {
                return Ok(signedIn.ToDto());
            }

            errors.AddModelError("currentPassword", "The current password is wrong");
        }
        catch (ArgumentException exception) when (exception.ParamName == "newPassword")
        {
            errors.AddModelError("newPassword", $"The password must be at least {Organizer.MinPasswordLength} characters");
        }

        return ValidationProblem(errors);
    }
}
