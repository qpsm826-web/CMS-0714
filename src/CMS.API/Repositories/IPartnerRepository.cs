using CMS.API.Models;

namespace CMS.API.Repositories;

public interface IPartnerRepository
{
    Task<IEnumerable<Partner>> GetAllAsync();
    Task<IEnumerable<Partner>> QueryAsync(PartnerQuery query);
    Task<Partner?> GetByIdAsync(short pkid);
    Task<bool> ExistsAsync(short pkid);
    Task<Partner> CreateAsync(PartnerRequest request);
    Task<Partner?> UpdateAsync(PartnerRequest request);
    Task<bool> DeleteAsync(short pkid);
    Task<int> GetDependentCountAsync(short pkid);
}
