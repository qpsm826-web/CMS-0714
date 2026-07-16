using CMS.API.Models;

namespace CMS.API.Repositories;

public interface IAuthRepository
{
    /// <summary>Load the login credential for a UserId, or null when no such user exists.</summary>
    Task<AppUserCredential?> GetCredentialAsync(string userId);

    /// <summary>Every RoleId assigned to the user via AppUserRole.</summary>
    Task<IReadOnlyList<string>> GetRoleIdsAsync(string userId);

    /// <summary>The JWT signing secret (symmetricSecurityKey) from SysConfig 'appConfig'.</summary>
    Task<string> GetSigningSecretAsync();

    /// <summary>
    /// Update only the UserName of the given user. Nothing else on dbo.AppUser is touched —
    /// UserId is the immutable PK and PasswordHash / IsActive stay as they are.
    /// </summary>
    Task UpdateUserNameAsync(string userId, string userName);

    /// <summary>
    /// Store a new password for the user: set PasswordHash to the given SHA-256 hash and stamp
    /// PasswordUpdatedTime to the current UTC time. The caller has already verified the current
    /// password and enforced the complexity policy; only the pre-computed hash reaches here.
    /// </summary>
    Task UpdatePasswordAsync(string userId, string passwordHash);
}
