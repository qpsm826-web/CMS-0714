namespace CMS.API.Models;

/// <summary>Search DTO for dbo.AppRole.</summary>
public class AppRoleQuery
{
    /// <summary>LIKE match against RoleId, RoleName and Description.</summary>
    public string? Keyword { get; set; }

    public int? PermissionLevelFrom { get; set; }

    public int? PermissionLevelTo { get; set; }
}
