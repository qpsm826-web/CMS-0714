namespace CMS.API.Models;

/// <summary>
/// Response model for dbo.AppUser (PK = UserId, a string; pkid is a non-PK IDENTITY).
/// PasswordHash is intentionally never projected onto this model.
/// </summary>
public class AppUser
{
    /// <summary>Non-PK IDENTITY surrogate number, read-only.</summary>
    public int Pkid { get; set; }

    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    /// <summary>When the password was last set (create or reset). Stored as UTC.</summary>
    public DateTime? PasswordUpdatedTime { get; set; }

    /// <summary>Number of roles assigned to this user (n-n via AppUserRole).</summary>
    public int RoleCount { get; set; }

    /// <summary>Roles assigned to this user; populated on single-record reads only.</summary>
    public List<AppRoleLookup> Roles { get; set; } = [];
}
