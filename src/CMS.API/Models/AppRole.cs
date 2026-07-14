namespace CMS.API.Models;

/// <summary>Response model for dbo.AppRole (PK = RoleId).</summary>
public class AppRole
{
    public int Pkid { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public int PermissionLevel { get; set; }
    public string? Description { get; set; }

    /// <summary>Number of users assigned to this role (n-n via AppUserRole).</summary>
    public int UserCount { get; set; }

    /// <summary>Users assigned to this role; populated on single-record reads only.</summary>
    public List<AppUserLookup> Users { get; set; } = [];
}
