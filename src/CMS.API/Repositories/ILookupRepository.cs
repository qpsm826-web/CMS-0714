using CMS.API.Models;

namespace CMS.API.Repositories;

public interface ILookupRepository
{
    Task<IEnumerable<AppUserLookup>> GetAppUsersAsync();
    Task<IEnumerable<AppRoleLookup>> GetAppRolesAsync();
    Task<IEnumerable<PublishStatusLookup>> GetPublishStatusesAsync();
    Task<IEnumerable<PartnerLookup>> GetPartnersAsync();
    Task<IEnumerable<CourseGroupLookup>> GetCourseGroupsAsync();
    Task<IEnumerable<CertificationLookup>> GetCertificationsAsync();
    Task<IEnumerable<JobCategoryLookup>> GetJobCategoriesAsync();
    Task<IEnumerable<CourseLookup>> GetCoursesAsync();
    Task<IEnumerable<TrainingCenterLookup>> GetTrainingCentersAsync();

    /// <summary>Resolve a typed PromoCode to a Promotion2 row; null when no such code exists.</summary>
    Task<PromotionLookup?> GetPromotionByCodeAsync(string promoCode);
}
