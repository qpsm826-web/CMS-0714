using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Write DTO for dbo.AppRole. RoleId is the PK and is immutable after create.</summary>
public class AppRoleRequest
{
    [Required]
    [StringLength(200)]
    public string RoleId { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string RoleName { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int PermissionLevel { get; set; } = 100;

    [StringLength(400)]
    public string? Description { get; set; }

    /// <summary>UserIds assigned to this role (n-n via AppUserRole).</summary>
    public List<string> Users { get; set; } = [];
}
