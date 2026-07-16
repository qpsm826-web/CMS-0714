using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>
/// Body of PUT /api/auth/profile. Carries only the editable UserName — the target UserId is
/// taken from the caller's JWT, never from the body, so a user can only rename themselves.
/// </summary>
public class UpdateProfileRequest
{
    [Required]
    [StringLength(200)]
    public string UserName { get; set; } = string.Empty;
}
