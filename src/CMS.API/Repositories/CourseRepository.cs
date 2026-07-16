using System.Data;
using CMS.API.Auditing;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class CourseRepository : ICourseRepository
{
    private const string AuditTable = "Course";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly RowAuditWriter _auditWriter;

    public CourseRepository(IDbConnectionFactory connectionFactory, RowAuditWriter auditWriter)
    {
        _connectionFactory = connectionFactory;
        _auditWriter = auditWriter;
    }

    private const string SelectList = """
        SELECT  c.pkid                    AS Pkid,
                c.Title                   AS Title,
                c.OfficialTitle           AS OfficialTitle,
                c.CourseId                AS CourseId,
                c.ProdCourseId            AS ProdCourseId,
                c.FriendlyUrl             AS FriendlyUrl,
                c.DisplayOrder            AS DisplayOrder,
                c.Partner_pkid            AS PartnerPkid,
                c.CourseGroup_pkid        AS CourseGroupPkid,
                c.PublishStatus_pkid      AS PublishStatusPkid,
                c.ScheduleOn              AS ScheduleOn,
                c.ScheduleOff             AS ScheduleOff,
                c.Hour                    AS Hour,
                c.ListPrice               AS ListPrice,
                c.LearningCredit          AS LearningCredit,
                c.Material                AS Material,
                c.Objective               AS Objective,
                c.Target                  AS Target,
                c.Prerequisites           AS Prerequisites,
                c.Outline                 AS Outline,
                c.TowardCertOrExam        AS TowardCertOrExam,
                c.Note                    AS Note,
                c.OtherInfo               AS OtherInfo,
                c.CanRepeat               AS CanRepeat,
                (SELECT COUNT(1) FROM dbo.CourseInCertification ic WHERE ic.Course_pkid = c.pkid) AS CertificationCount,
                (SELECT COUNT(1) FROM dbo.CourseJobCategories jc WHERE jc.Course_pkid = c.pkid) AS JobCategoryCount,
                p.pkid                    AS Pkid,
                p.Name                    AS Name,
                cg.pkid                   AS Pkid,
                cg.Description            AS Description,
                ps.pkid                   AS Pkid,
                ps.Description            AS Description
        FROM    dbo.Course c
        JOIN    dbo.Partner p ON p.pkid = c.Partner_pkid
        LEFT JOIN dbo.CourseGroup cg ON cg.pkid = c.CourseGroup_pkid
        JOIN    dbo.PublishStatus ps ON ps.pkid = c.PublishStatus_pkid
        """;

    // Root columns only (no nav objects, no n-n counts/lists) — the shape compared for the audit,
    // so replacing certifications / job categories never shows up as a changed "column".
    private const string SelectRow = """
        SELECT  pkid               AS Pkid,
                Title              AS Title,
                OfficialTitle      AS OfficialTitle,
                CourseId           AS CourseId,
                ProdCourseId       AS ProdCourseId,
                FriendlyUrl        AS FriendlyUrl,
                DisplayOrder       AS DisplayOrder,
                Partner_pkid       AS PartnerPkid,
                CourseGroup_pkid   AS CourseGroupPkid,
                PublishStatus_pkid AS PublishStatusPkid,
                ScheduleOn         AS ScheduleOn,
                ScheduleOff        AS ScheduleOff,
                Hour               AS Hour,
                ListPrice          AS ListPrice,
                LearningCredit     AS LearningCredit,
                Material           AS Material,
                Objective          AS Objective,
                Target             AS Target,
                Prerequisites      AS Prerequisites,
                Outline            AS Outline,
                TowardCertOrExam   AS TowardCertOrExam,
                Note               AS Note,
                OtherInfo          AS OtherInfo,
                CanRepeat          AS CanRepeat
        FROM    dbo.Course
        """;

    private static Task<Course?> LoadRowOnAsync(IDbConnection conn, IDbTransaction? tx, int pkid) =>
        conn.QuerySingleOrDefaultAsync<Course>($"{SelectRow} WHERE pkid = @Pkid", new { Pkid = pkid }, tx);

    private const string SelectCertificationsOfCourse = """
        SELECT  cert.pkid          AS Pkid,
                RTRIM(cert.Title)  AS Title,
                cert.Partner_pkid  AS PartnerPkid
        FROM    dbo.CourseInCertification ic
        JOIN    dbo.Certification cert ON cert.pkid = ic.Certification_pkid
        WHERE   ic.Course_pkid = @Pkid
        ORDER BY cert.Partner_pkid ASC, cert.Title ASC
        """;

    private const string SelectJobCategoriesOfCourse = """
        SELECT  jc.pkid        AS Pkid,
                jc.Description AS Description
        FROM    dbo.CourseJobCategories cjc
        JOIN    dbo.JobCategory jc ON jc.pkid = cjc.JobCategory_pkid
        WHERE   cjc.Course_pkid = @Pkid
        ORDER BY jc.pkid ASC
        """;

    private static Course MapCourse(Course course, PartnerLookup partner, CourseGroupLookup? courseGroup, PublishStatusLookup publishStatus)
    {
        course.Partner = partner;
        course.CourseGroup = courseGroup;
        course.PublishStatus = publishStatus;
        return course;
    }

    private async Task<IEnumerable<Course>> QueryCoursesAsync(IDbConnection conn, string sql, object? parameters)
    {
        return await conn.QueryAsync<Course, PartnerLookup, CourseGroupLookup, PublishStatusLookup, Course>(
            sql,
            MapCourse,
            parameters,
            splitOn: "Pkid,Pkid,Pkid");
    }

    public async Task<IEnumerable<Course>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await QueryCoursesAsync(conn, $"{SelectList} ORDER BY c.DisplayOrder ASC, c.pkid ASC", null);
    }

    public async Task<IEnumerable<Course>> QueryAsync(CourseQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("""
                (c.Title LIKE @Keyword OR c.OfficialTitle LIKE @Keyword OR c.CourseId LIKE @Keyword
                 OR c.ProdCourseId LIKE @Keyword OR c.FriendlyUrl LIKE @Keyword)
                """);
            parameters.Add("Keyword", $"%{query.Keyword.Trim()}%");
        }

        if (query.PartnerPkid.HasValue)
        {
            where.Add("c.Partner_pkid = @PartnerPkid");
            parameters.Add("PartnerPkid", query.PartnerPkid.Value);
        }

        if (query.CourseGroupPkid.HasValue)
        {
            where.Add("c.CourseGroup_pkid = @CourseGroupPkid");
            parameters.Add("CourseGroupPkid", query.CourseGroupPkid.Value);
        }

        if (query.PublishStatusPkid.HasValue)
        {
            where.Add("c.PublishStatus_pkid = @PublishStatusPkid");
            parameters.Add("PublishStatusPkid", query.PublishStatusPkid.Value);
        }

        if (query.ScheduleOnFrom.HasValue)
        {
            where.Add("c.ScheduleOn >= @ScheduleOnFrom");
            parameters.Add("ScheduleOnFrom", query.ScheduleOnFrom.Value);
        }

        if (query.ScheduleOnTo.HasValue)
        {
            where.Add("c.ScheduleOn <= @ScheduleOnTo");
            parameters.Add("ScheduleOnTo", query.ScheduleOnTo.Value);
        }

        if (query.ScheduleOffFrom.HasValue)
        {
            where.Add("c.ScheduleOff >= @ScheduleOffFrom");
            parameters.Add("ScheduleOffFrom", query.ScheduleOffFrom.Value);
        }

        if (query.ScheduleOffTo.HasValue)
        {
            where.Add("c.ScheduleOff <= @ScheduleOffTo");
            parameters.Add("ScheduleOffTo", query.ScheduleOffTo.Value);
        }

        if (query.CanRepeat.HasValue)
        {
            where.Add("c.CanRepeat = @CanRepeat");
            parameters.Add("CanRepeat", query.CanRepeat.Value);
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + " ORDER BY c.DisplayOrder ASC, c.pkid ASC";

        using var conn = _connectionFactory.CreateConnection();
        return await QueryCoursesAsync(conn, sql, parameters);
    }

    public async Task<Course?> GetByIdAsync(int pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var courses = await QueryCoursesAsync(conn, $"{SelectList} WHERE c.pkid = @Pkid", new { Pkid = pkid });
        var course = courses.SingleOrDefault();
        if (course is null)
        {
            return null;
        }

        var certifications = await conn.QueryAsync<CertificationLookup>(SelectCertificationsOfCourse, new { Pkid = pkid });
        course.Certifications = certifications.ToList();

        var jobCategories = await conn.QueryAsync<JobCategoryLookup>(SelectJobCategoriesOfCourse, new { Pkid = pkid });
        course.JobCategories = jobCategories.ToList();

        return course;
    }

    public async Task<Course> CreateAsync(CourseRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var newPkid = await conn.ExecuteScalarAsync<int>("""
            INSERT INTO dbo.Course
                (Title, OfficialTitle, CourseId, ProdCourseId, FriendlyUrl, DisplayOrder,
                 Partner_pkid, CourseGroup_pkid, PublishStatus_pkid, ScheduleOn, ScheduleOff,
                 Hour, ListPrice, LearningCredit, Material, Objective, Target, Prerequisites,
                 Outline, TowardCertOrExam, Note, OtherInfo, CanRepeat)
            VALUES
                (@Title, @OfficialTitle, @CourseId, @ProdCourseId, @FriendlyUrl, @DisplayOrder,
                 @PartnerPkid, @CourseGroupPkid, @PublishStatusPkid, @ScheduleOn, @ScheduleOff,
                 @Hour, @ListPrice, @LearningCredit, @Material, @Objective, @Target, @Prerequisites,
                 @Outline, @TowardCertOrExam, @Note, @OtherInfo, @CanRepeat);
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """,
            RequestParameters(request),
            tx);

        await ReplaceCertificationsAsync(conn, tx, newPkid, request.CertificationPkids);
        await ReplaceJobCategoriesAsync(conn, tx, newPkid, request.JobCategoryPkids);

        var created = (await LoadRowOnAsync(conn, tx, newPkid))!;
        await _auditWriter.LogInsertAsync(AuditTable, created, conn, tx);
        tx.Commit();

        return (await GetByIdAsync(newPkid))!;
    }

    public async Task<Course?> UpdateAsync(CourseRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // Load the pre-update row so the audit lists exactly the columns that change.
        var before = await LoadRowOnAsync(conn, tx, request.Pkid);
        if (before is null)
        {
            tx.Rollback();
            return null;
        }

        // pkid is IDENTITY and immutable — only the payload columns are updated.
        await conn.ExecuteAsync("""
            UPDATE dbo.Course
            SET    Title              = @Title,
                   OfficialTitle      = @OfficialTitle,
                   CourseId           = @CourseId,
                   ProdCourseId       = @ProdCourseId,
                   FriendlyUrl        = @FriendlyUrl,
                   DisplayOrder       = @DisplayOrder,
                   Partner_pkid       = @PartnerPkid,
                   CourseGroup_pkid   = @CourseGroupPkid,
                   PublishStatus_pkid = @PublishStatusPkid,
                   ScheduleOn         = @ScheduleOn,
                   ScheduleOff        = @ScheduleOff,
                   Hour               = @Hour,
                   ListPrice          = @ListPrice,
                   LearningCredit     = @LearningCredit,
                   Material           = @Material,
                   Objective          = @Objective,
                   Target             = @Target,
                   Prerequisites      = @Prerequisites,
                   Outline            = @Outline,
                   TowardCertOrExam   = @TowardCertOrExam,
                   Note               = @Note,
                   OtherInfo          = @OtherInfo,
                   CanRepeat          = @CanRepeat
            WHERE  pkid = @Pkid
            """,
            RequestParameters(request),
            tx);

        await ReplaceCertificationsAsync(conn, tx, request.Pkid, request.CertificationPkids);
        await ReplaceJobCategoriesAsync(conn, tx, request.Pkid, request.JobCategoryPkids);

        var after = (await LoadRowOnAsync(conn, tx, request.Pkid))!;
        await _auditWriter.LogUpdateAsync(AuditTable, before, after, conn, tx);
        tx.Commit();

        return await GetByIdAsync(request.Pkid);
    }

    public async Task<bool> DeleteAsync(int pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        // Load the row first so the audit can record its first string column.
        var row = await LoadRowOnAsync(conn, tx, pkid);
        if (row is null)
        {
            tx.Rollback();
            return false;
        }

        // CourseInCertification / CourseJobCategories are Course's own n-n rows — always
        // cleared with the course rather than relying on the DB's ON DELETE CASCADE.
        await conn.ExecuteAsync("DELETE FROM dbo.CourseInCertification WHERE Course_pkid = @Pkid", new { Pkid = pkid }, tx);
        await conn.ExecuteAsync("DELETE FROM dbo.CourseJobCategories WHERE Course_pkid = @Pkid", new { Pkid = pkid }, tx);

        await conn.ExecuteAsync("DELETE FROM dbo.Course WHERE pkid = @Pkid", new { Pkid = pkid }, tx);
        await _auditWriter.LogDeleteAsync(AuditTable, row, conn, tx);
        tx.Commit();

        return true;
    }

    /// <summary>CourseFAQ, CourseRelatedLink and HotCourse all carry a real FK constraint against
    /// Course.pkid.</summary>
    public async Task<int> GetDependentCountAsync(int pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>("""
            SELECT
                (SELECT COUNT(1) FROM dbo.CourseFAQ         WHERE Course_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.CourseRelatedLink WHERE Course_pkid = @Pkid) +
                (SELECT COUNT(1) FROM dbo.HotCourse         WHERE Course_pkid = @Pkid)
            """,
            new { Pkid = pkid });
    }

    private static object RequestParameters(CourseRequest request) => new
    {
        request.Pkid,
        request.Title,
        request.OfficialTitle,
        request.CourseId,
        request.ProdCourseId,
        request.FriendlyUrl,
        request.DisplayOrder,
        request.PartnerPkid,
        request.CourseGroupPkid,
        request.PublishStatusPkid,
        request.ScheduleOn,
        request.ScheduleOff,
        request.Hour,
        request.ListPrice,
        request.LearningCredit,
        request.Material,
        request.Objective,
        request.Target,
        request.Prerequisites,
        request.Outline,
        request.TowardCertOrExam,
        request.Note,
        request.OtherInfo,
        request.CanRepeat
    };

    /// <summary>n-n write pattern: delete-then-reinsert the CourseInCertification rows for this course.</summary>
    private static async Task ReplaceCertificationsAsync(IDbConnection conn, IDbTransaction tx, int coursePkid, IEnumerable<int> certificationPkids)
    {
        await conn.ExecuteAsync(
            "DELETE FROM dbo.CourseInCertification WHERE Course_pkid = @CoursePkid",
            new { CoursePkid = coursePkid },
            tx);

        var rows = certificationPkids
            .Distinct()
            .Select(certificationPkid => new { CoursePkid = coursePkid, CertificationPkid = certificationPkid })
            .ToList();

        if (rows.Count > 0)
        {
            await conn.ExecuteAsync(
                "INSERT INTO dbo.CourseInCertification (Course_pkid, Certification_pkid) VALUES (@CoursePkid, @CertificationPkid)",
                rows,
                tx);
        }
    }

    /// <summary>n-n write pattern: delete-then-reinsert the CourseJobCategories rows for this course.</summary>
    private static async Task ReplaceJobCategoriesAsync(IDbConnection conn, IDbTransaction tx, int coursePkid, IEnumerable<short> jobCategoryPkids)
    {
        await conn.ExecuteAsync(
            "DELETE FROM dbo.CourseJobCategories WHERE Course_pkid = @CoursePkid",
            new { CoursePkid = coursePkid },
            tx);

        var rows = jobCategoryPkids
            .Distinct()
            .Select(jobCategoryPkid => new { CoursePkid = coursePkid, JobCategoryPkid = jobCategoryPkid })
            .ToList();

        if (rows.Count > 0)
        {
            await conn.ExecuteAsync(
                "INSERT INTO dbo.CourseJobCategories (Course_pkid, JobCategory_pkid) VALUES (@CoursePkid, @JobCategoryPkid)",
                rows,
                tx);
        }
    }
}
