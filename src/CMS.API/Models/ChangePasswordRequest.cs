using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>
/// Body of POST /api/auth/change-password. The target UserId is taken from the caller's JWT,
/// never from the body, so a user can only change their own password. No hash ever appears here —
/// the three plaintext values are compared/hashed server-side and discarded.
/// </summary>
public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    public string ConfirmPassword { get; set; } = string.Empty;
}
