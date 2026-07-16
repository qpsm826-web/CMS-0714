using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>
/// Write DTO for dbo.AppUser. UserId is the PK and is immutable after create.
/// PasswordHash is never accepted from the client — it is managed entirely on the backend.
/// </summary>
public class AppUserRequest
{
    [Required]
    [StringLength(200)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string UserName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>RoleIds assigned to this user (n-n via AppUserRole).</summary>
    public List<string> Roles { get; set; } = [];
}
