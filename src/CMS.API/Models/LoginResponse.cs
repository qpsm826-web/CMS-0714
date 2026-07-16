namespace CMS.API.Models;

/// <summary>User profile returned on a successful login. Never carries PasswordHash.</summary>
public class LoginResponse
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;

    /// <summary>Signed JWT access token; valid for 24 hours from issue.</summary>
    public string AccessToken { get; set; } = string.Empty;
}
