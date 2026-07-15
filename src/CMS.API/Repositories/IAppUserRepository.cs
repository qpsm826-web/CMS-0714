using CMS.API.Models;

namespace CMS.API.Repositories;

public interface IAppUserRepository
{
    Task<IEnumerable<AppUser>> GetAllAsync();
    Task<IEnumerable<AppUser>> QueryAsync(AppUserQuery query);
    Task<AppUser?> GetByIdAsync(string userId);
    Task<bool> ExistsAsync(string userId);
    Task<AppUser> CreateAsync(AppUserRequest request);
    Task<AppUser?> UpdateAsync(AppUserRequest request);
    Task<bool> DeleteAsync(string userId);

    /// <summary>Reset the user's password to the system default. Returns false if the user is missing.</summary>
    Task<bool> ResetPasswordAsync(string userId);
}
