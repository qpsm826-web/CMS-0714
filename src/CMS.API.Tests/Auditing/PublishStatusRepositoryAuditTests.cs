using System.Security.Claims;
using CMS.API.Auditing;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Http;
using Moq;

namespace CMS.API.Tests.Auditing;

/// <summary>
/// Proves the RowAudit wiring on a real retrofitted repository, end to end, against an in-memory
/// SQLite <c>dbo</c> schema (see <see cref="SqliteAuditTestDb"/>). PublishStatus is the simplest
/// retrofit — a single table, client-supplied PK, no navigation objects — so it isolates the audit
/// behaviour that every repository shares: Insert / Update / Delete each write one dbo.RowAudit row
/// in the same transaction as the change, and a change that never happens writes nothing.
/// </summary>
public class PublishStatusRepositoryAuditTests
{
    private const string Schema = """
        CREATE TABLE dbo.PublishStatus (
            pkid           INTEGER NOT NULL PRIMARY KEY,
            Description    TEXT    NOT NULL,
            IsDraft        INTEGER NOT NULL,
            IsPublished    INTEGER NOT NULL,
            IsDiscontinued INTEGER NOT NULL
        );
        CREATE TABLE dbo.RowAudit (
            pkid             INTEGER NOT NULL PRIMARY KEY,
            TableName        TEXT    NOT NULL,
            UserName         TEXT    NOT NULL,
            PrimaryKeyValues TEXT    NOT NULL,
            ActionType       TEXT    NOT NULL,
            ActionDesc       TEXT        NULL,
            [DateTime]       TEXT    NOT NULL
        );
        """;

    private const string ActingUser = "auditor";

    private static PublishStatusRepository RepositoryOn(SqliteAuditTestDb db)
    {
        // A signed-in user so the audit's UserName column is a known value.
        var identity = new ClaimsIdentity(new[] { new Claim("userName", ActingUser) }, "test");
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(new DefaultHttpContext { User = new ClaimsPrincipal(identity) });

        var writer = new RowAuditWriter(accessor.Object);
        return new PublishStatusRepository(db, writer);
    }

    private static PublishStatusRequest Request(byte pkid, string description, bool isDraft = true,
        bool isPublished = false, bool isDiscontinued = false) => new()
    {
        Pkid = pkid,
        Description = description,
        IsDraft = isDraft,
        IsPublished = isPublished,
        IsDiscontinued = isDiscontinued
    };

    [Fact]
    public async Task Create_WritesAnInsertAudit_WithTheFirstStringColumn()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        await repo.CreateAsync(Request(10, "草稿"));

        var audit = Assert.Single(db.ReadAudits());
        Assert.Equal("PublishStatus", audit.TableName);
        Assert.Equal(ActingUser, audit.UserName);
        Assert.Equal("10", audit.PrimaryKeyValues);
        Assert.Equal("Insert", audit.ActionType);
        Assert.Equal("草稿", audit.ActionDesc);   // Description is the first string property
    }

    [Fact]
    public async Task Update_WritesAnUpdateAudit_ListingExactlyTheChangedColumns()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        await repo.CreateAsync(Request(20, "原本", isDraft: true, isPublished: false));
        // Change Description and IsPublished only; IsDraft/IsDiscontinued stay the same.
        await repo.UpdateAsync(Request(20, "已發布", isDraft: true, isPublished: true, isDiscontinued: false));

        var audits = db.ReadAudits();
        Assert.Equal(2, audits.Count);

        var update = audits[1];
        Assert.Equal("Update", update.ActionType);
        Assert.Equal("20", update.PrimaryKeyValues);
        Assert.Equal("Description, IsPublished", update.ActionDesc);
    }

    [Fact]
    public async Task Delete_WritesADeleteAudit_WithTheFirstStringColumn()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        await repo.CreateAsync(Request(30, "待刪除"));
        var deleted = await repo.DeleteAsync(30);

        Assert.True(deleted);
        var audits = db.ReadAudits();
        Assert.Equal(2, audits.Count);

        var delete = audits[1];
        Assert.Equal("Delete", delete.ActionType);
        Assert.Equal("30", delete.PrimaryKeyValues);
        Assert.Equal("待刪除", delete.ActionDesc);
    }

    [Fact]
    public async Task Update_ThatChangesNothing_WritesNoAuditRow()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        await repo.CreateAsync(Request(40, "不變"));
        // Re-save the identical values — no column changes, so no Update audit row.
        await repo.UpdateAsync(Request(40, "不變"));

        var audit = Assert.Single(db.ReadAudits());
        Assert.Equal("Insert", audit.ActionType);
    }

    [Fact]
    public async Task Update_OfMissingRow_ChangesNothing_AndWritesNoAudit()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        var result = await repo.UpdateAsync(Request(99, "不存在"));

        Assert.Null(result);
        Assert.Empty(db.ReadAudits());
    }

    [Fact]
    public async Task Delete_OfMissingRow_ChangesNothing_AndWritesNoAudit()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        var result = await repo.DeleteAsync(99);

        Assert.False(result);
        Assert.Empty(db.ReadAudits());
    }

    [Fact]
    public async Task FailedCreate_RollsBack_LeavingNoAuditRow()
    {
        using var db = new SqliteAuditTestDb(Schema);
        var repo = RepositoryOn(db);

        await repo.CreateAsync(Request(50, "第一次"));
        // A second insert with the same PK violates the primary key and throws — the audit insert
        // that follows the row insert is never reached, so no second audit row appears.
        await Assert.ThrowsAnyAsync<Exception>(() => repo.CreateAsync(Request(50, "重複")));

        var audit = Assert.Single(db.ReadAudits());
        Assert.Equal("Insert", audit.ActionType);
        Assert.Equal("第一次", audit.ActionDesc);
    }

    [Fact]
    public async Task FailedAuditInsert_RollsBackTheBusinessWrite()
    {
        // Here dbo.RowAudit carries a NOT NULL column the writer never populates, so the audit
        // INSERT throws AFTER the business row was inserted. That proves the audit runs inside the
        // write's own transaction: its failure must roll the business write back too.
        const string schemaWithStrictAudit = """
            CREATE TABLE dbo.PublishStatus (
                pkid           INTEGER NOT NULL PRIMARY KEY,
                Description    TEXT    NOT NULL,
                IsDraft        INTEGER NOT NULL,
                IsPublished    INTEGER NOT NULL,
                IsDiscontinued INTEGER NOT NULL
            );
            CREATE TABLE dbo.RowAudit (
                pkid             INTEGER NOT NULL PRIMARY KEY,
                TableName        TEXT    NOT NULL,
                UserName         TEXT    NOT NULL,
                PrimaryKeyValues TEXT    NOT NULL,
                ActionType       TEXT    NOT NULL,
                ActionDesc       TEXT        NULL,
                [DateTime]       TEXT    NOT NULL,
                Required         TEXT    NOT NULL   -- the writer never sets this, so its INSERT fails
            );
            """;
        using var db = new SqliteAuditTestDb(schemaWithStrictAudit);
        var repo = RepositoryOn(db);

        await Assert.ThrowsAnyAsync<Exception>(() => repo.CreateAsync(Request(60, "回滾")));

        // The business row was rolled back with the failed audit, and no audit row survived.
        Assert.Equal(0, db.CountRows("PublishStatus"));
        Assert.Empty(db.ReadAudits());
    }
}
