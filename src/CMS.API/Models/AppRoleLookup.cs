namespace CMS.API.Models;

/// <summary>Slim lookup projection of dbo.AppRole, used for the user's role multiselect.</summary>
public class AppRoleLookup
{
    public string RoleId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public int PermissionLevel { get; set; }

    /// <summary>Display label, e.g. "Administrator (Admin)".</summary>
    public string Label => $"{RoleName} ({RoleId})";
}
