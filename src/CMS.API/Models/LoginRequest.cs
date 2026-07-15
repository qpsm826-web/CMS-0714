using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Credentials posted to POST /api/auth/login.</summary>
public class LoginRequest
{
    [Required]
    [StringLength(200)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
