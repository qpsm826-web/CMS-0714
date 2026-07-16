using System.Security.Claims;
using CMS.API.Models;
using CMS.API.Repositories;
using CMS.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthRepository _repository;

    public AuthController(IAuthRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Authenticate a user against dbo.AppUser and return a 24-hour JWT on success.
    /// Every credential failure yields the same generic 401 — the response never reveals
    /// which check (unknown user, inactive account, or wrong password) failed.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var credential = await _repository.GetCredentialAsync(request.UserId);

        if (credential is null
            || !credential.IsActive
            || !PasswordHasher.Verify(request.Password, credential.PasswordHash))
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid credentials",
                Detail = "帳號或密碼錯誤。"
            });
        }

        var roleIds = await _repository.GetRoleIdsAsync(credential.UserId);
        var secret = await _repository.GetSigningSecretAsync();
        var accessToken = JwtTokenGenerator.Generate(
            secret, credential.UserId, credential.UserName, roleIds);

        return Ok(new LoginResponse
        {
            UserId = credential.UserId,
            UserName = credential.UserName,
            AccessToken = accessToken
        });
    }

    /// <summary>
    /// Rename the signed-in user. The target UserId is taken from the JWT (the "userId" claim),
    /// never from the request body, so a caller can only change their own UserName — UserId and
    /// roles are not editable here. UserName is required and stored trimmed.
    /// </summary>
    [Authorize]
    [HttpPut("profile")]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileResponse>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = User.FindFirstValue("userId");
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var userName = request.UserName?.Trim();
        if (string.IsNullOrWhiteSpace(userName))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid user name",
                Detail = "使用者名稱不可空白。"
            });
        }

        await _repository.UpdateUserNameAsync(userId, userName);

        return Ok(new ProfileResponse { UserId = userId, UserName = userName });
    }

    /// <summary>
    /// Change the signed-in user's password. The target UserId comes from the JWT ("userId" claim),
    /// never the body. In order: the current password must match the stored PasswordHash; the new
    /// password must satisfy the complexity policy; the confirmation must equal the new password.
    /// On success PasswordHash is set to SHA-256(new password) and PasswordUpdatedTime is stamped.
    /// No password value or hash is ever read back or returned.
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = User.FindFirstValue("userId");
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        // 1. Verify the current password against the stored hash — change nothing if it fails.
        var credential = await _repository.GetCredentialAsync(userId);
        if (credential is null
            || !PasswordHasher.Verify(request.CurrentPassword, credential.PasswordHash))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid current password",
                Detail = "目前密碼錯誤。"
            });
        }

        // 2. Enforce new-password complexity (length + character-class coverage).
        if (!PasswordPolicy.IsCompliant(request.NewPassword))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Password does not meet complexity requirements",
                Detail = PasswordPolicy.ComplexityMessage
            });
        }

        // 3. New password and its confirmation must match.
        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Passwords do not match",
                Detail = "新密碼與確認密碼不相符。"
            });
        }

        // 4. Persist SHA-256(new password); the repository stamps PasswordUpdatedTime.
        await _repository.UpdatePasswordAsync(userId, PasswordHasher.Hash(request.NewPassword));
        return NoContent();
    }
}
