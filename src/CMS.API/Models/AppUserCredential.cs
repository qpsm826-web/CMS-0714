namespace CMS.API.Models;

/// <summary>
/// Repository-internal projection of dbo.AppUser used only to verify a login.
/// It carries PasswordHash so the controller can compare it, and is NEVER serialized
/// onto an HTTP response — LoginResponse is the client-facing shape.
/// </summary>
public class AppUserCredential
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
}
