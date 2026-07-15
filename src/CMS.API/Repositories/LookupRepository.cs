using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class LookupRepository : ILookupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LookupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<AppUserLookup>> GetAppUsersAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppUserLookup>("""
            SELECT  UserId   AS UserId,
                    UserName AS UserName,
                    IsActive AS IsActive
            FROM    dbo.AppUser
            ORDER BY UserName
            """);
    }

    public async Task<IEnumerable<AppRoleLookup>> GetAppRolesAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<AppRoleLookup>("""
            SELECT  RoleId          AS RoleId,
                    RoleName        AS RoleName,
                    PermissionLevel AS PermissionLevel
            FROM    dbo.AppRole
            ORDER BY PermissionLevel, RoleId
            """);
    }

    public async Task<IEnumerable<PublishStatusLookup>> GetPublishStatusesAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<PublishStatusLookup>("""
            SELECT  pkid        AS Pkid,
                    Description AS Description
            FROM    dbo.PublishStatus
            ORDER BY pkid ASC
            """);
    }

    public async Task<IEnumerable<PartnerLookup>> GetPartnersAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<PartnerLookup>("""
            SELECT  pkid AS Pkid,
                    Name AS Name
            FROM    dbo.Partner
            ORDER BY DisplayOrder ASC
            """);
    }

    public async Task<IEnumerable<CourseGroupLookup>> GetCourseGroupsAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<CourseGroupLookup>("""
            SELECT  pkid        AS Pkid,
                    Description AS Description
            FROM    dbo.CourseGroup
            ORDER BY pkid ASC
            """);
    }

    public async Task<IEnumerable<CertificationLookup>> GetCertificationsAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<CertificationLookup>("""
            SELECT  pkid              AS Pkid,
                    RTRIM(Title)      AS Title,
                    Partner_pkid      AS PartnerPkid
            FROM    dbo.Certification
            ORDER BY Partner_pkid ASC, Title ASC
            """);
    }

    public async Task<IEnumerable<JobCategoryLookup>> GetJobCategoriesAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<JobCategoryLookup>("""
            SELECT  pkid        AS Pkid,
                    Description AS Description
            FROM    dbo.JobCategory
            ORDER BY pkid ASC
            """);
    }

    public async Task<IEnumerable<CourseLookup>> GetCoursesAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<CourseLookup>("""
            SELECT  pkid     AS Pkid,
                    CourseId AS CourseId,
                    Title    AS Title
            FROM    dbo.Course
            ORDER BY CourseId ASC
            """);
    }

    public async Task<IEnumerable<TrainingCenterLookup>> GetTrainingCentersAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<TrainingCenterLookup>("""
            SELECT  pkid AS Pkid,
                    Name AS Name
            FROM    dbo.TrainingCenter
            ORDER BY DisplayOrder ASC
            """);
    }

    public async Task<PromotionLookup?> GetPromotionByCodeAsync(string promoCode)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<PromotionLookup>("""
            SELECT  pkid        AS Pkid,
                    PromoCode   AS PromoCode,
                    Topic       AS Topic,
                    Description AS Description
            FROM    dbo.Promotion2
            WHERE   PromoCode = @PromoCode
            """,
            new { PromoCode = promoCode });
    }
}
