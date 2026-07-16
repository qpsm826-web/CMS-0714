using System.Security.Claims;
using CMS.API.Auditing;
using Microsoft.AspNetCore.Http;
using Moq;

namespace CMS.API.Tests.Auditing;

/// <summary>
/// Unit tests for the reflection core of <see cref="RowAuditWriter"/>: how it derives
/// PrimaryKeyValues, ActionDesc, ActionType and UserName from an arbitrary entity. The actual
/// Dapper INSERT is DB-backed and not exercised here — the <c>Build*</c> methods return the row
/// that would be written, so every rule is asserted without a database.
/// </summary>
public class RowAuditWriterTests
{
    /// <summary>Flat entity whose first string property (Name) is the audit description source.</summary>
    private class SampleEntity
    {
        public int Pkid { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; }
    }

    private static RowAuditWriter WriterFor(ClaimsPrincipal? user)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext)
            .Returns(user is null ? null : new DefaultHttpContext { User = user });

        return new RowAuditWriter(accessor.Object);
    }

    private static ClaimsPrincipal UserNamed(string userName) =>
        new(new ClaimsIdentity(new[] { new Claim("userName", userName) }, "test"));

    [Fact]
    public void BuildInsert_UsesFirstStringProperty_AsActionDesc()
    {
        var writer = WriterFor(UserNamed("alice"));

        var audit = writer.BuildInsert(
            "Course",
            new SampleEntity { Pkid = 42, Name = "C# Basics", Description = "ignored" });

        Assert.Equal("Course", audit.TableName);
        Assert.Equal("alice", audit.UserName);
        Assert.Equal("42", audit.PrimaryKeyValues);
        Assert.Equal("Insert", audit.ActionType);
        Assert.Equal("C# Basics", audit.ActionDesc);
    }

    [Fact]
    public void BuildDelete_UsesFirstStringProperty_AsActionDesc()
    {
        var writer = WriterFor(UserNamed("alice"));

        var audit = writer.BuildDelete(
            "Course",
            new SampleEntity { Pkid = 7, Name = "Retired course" });

        Assert.Equal("Delete", audit.ActionType);
        Assert.Equal("7", audit.PrimaryKeyValues);
        Assert.Equal("Retired course", audit.ActionDesc);
    }

    [Fact]
    public void BuildUpdate_ListsExactlyTheChangedPropertyNames_CommaSeparated()
    {
        var writer = WriterFor(UserNamed("alice"));

        var before = new SampleEntity { Pkid = 5, Name = "A", Description = "x", DisplayOrder = 1, IsActive = true };
        var after = new SampleEntity { Pkid = 5, Name = "B", Description = "x", DisplayOrder = 2, IsActive = true };

        var audit = writer.BuildUpdate("Course", before, after);

        Assert.NotNull(audit);
        Assert.Equal("Update", audit!.ActionType);
        Assert.Equal("5", audit.PrimaryKeyValues);
        // Declaration order preserved; unchanged Description / IsActive excluded.
        Assert.Equal("Name, DisplayOrder", audit.ActionDesc);
    }

    [Fact]
    public void BuildUpdate_NothingChanged_ReturnsNull_AndChangedPropertiesIsEmpty()
    {
        var writer = WriterFor(UserNamed("alice"));

        var before = new SampleEntity { Pkid = 5, Name = "A", Description = "x", DisplayOrder = 1 };
        var after = new SampleEntity { Pkid = 5, Name = "A", Description = "x", DisplayOrder = 1 };

        Assert.Null(writer.BuildUpdate("Course", before, after));
        Assert.Empty(RowAuditWriter.ChangedProperties(before, after));
    }

    [Fact]
    public void PrimaryKeyValue_ReadsThePkidProperty()
    {
        Assert.Equal("123", RowAuditWriter.PrimaryKeyValue(new SampleEntity { Pkid = 123 }));
    }

    [Fact]
    public void ResolveUserName_FallsBackToSystem_WhenNoAuthenticatedUser()
    {
        // No HttpContext at all (e.g. a background call outside a request).
        var noContext = WriterFor(null);
        Assert.Equal("system", noContext.BuildInsert("Course", new SampleEntity { Pkid = 1, Name = "x" }).UserName);

        // A request with an anonymous (claim-less) principal resolves the same way.
        var anonymous = WriterFor(new ClaimsPrincipal(new ClaimsIdentity()));
        Assert.Equal("system", anonymous.ResolveUserName());
    }

    [Fact]
    public void ResolveUserName_ReadsTheUserNameClaim_WhenAuthenticated()
    {
        Assert.Equal("bob", WriterFor(UserNamed("bob")).ResolveUserName());
    }

    [Fact]
    public void BuildInsert_TruncatesActionDesc_At1000Characters()
    {
        var writer = WriterFor(UserNamed("alice"));
        var longName = new string('x', 1500);

        var audit = writer.BuildInsert("Course", new SampleEntity { Pkid = 1, Name = longName });

        Assert.Equal(RowAuditWriter.MaxActionDescLength, audit.ActionDesc!.Length);
        Assert.Equal(new string('x', RowAuditWriter.MaxActionDescLength), audit.ActionDesc);
    }

    [Fact]
    public void ResolveUserName_TruncatesToColumnWidth()
    {
        // AppUser.UserName is nvarchar(200) but RowAudit.UserName is nvarchar(100); the writer must
        // cap it so an over-long name never fails the in-transaction audit insert (which would roll
        // back the caller's business write).
        var name = WriterFor(UserNamed(new string('u', 250))).ResolveUserName();

        Assert.Equal(RowAuditWriter.MaxUserNameLength, name.Length);
        Assert.Equal(new string('u', RowAuditWriter.MaxUserNameLength), name);
    }

    /// <summary>Entity with DateOnly columns (like Course's ScheduleOn/ScheduleOff).</summary>
    private class DatedEntity
    {
        public int Pkid { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateOnly ScheduleOn { get; set; }
        public DateOnly? ScheduleOff { get; set; }
    }

    [Fact]
    public void ChangedProperties_DetectsDateOnlyDifferences_IncludingNullableTransitions()
    {
        var before = new DatedEntity { Pkid = 1, Name = "x", ScheduleOn = new DateOnly(2026, 1, 1), ScheduleOff = null };
        var after = new DatedEntity { Pkid = 1, Name = "x", ScheduleOn = new DateOnly(2026, 2, 1), ScheduleOff = new DateOnly(2026, 3, 1) };

        Assert.Equal(new[] { "ScheduleOn", "ScheduleOff" }, RowAuditWriter.ChangedProperties(before, after));
    }

    /// <summary>Entity whose first string property is null (no Name/Title value set).</summary>
    private class NoNameEntity
    {
        public int Pkid { get; set; }
        public string? Name { get; set; }
        public int Count { get; set; }
    }

    [Fact]
    public void BuildInsert_NullFirstStringProperty_YieldsNullActionDesc()
    {
        var audit = WriterFor(UserNamed("alice"))
            .BuildInsert("Thing", new NoNameEntity { Pkid = 9, Name = null });

        Assert.Equal("9", audit.PrimaryKeyValues);
        Assert.Null(audit.ActionDesc);
    }

    /// <summary>Entity with neither a pkid property nor any string property.</summary>
    private class KeylessEntity
    {
        public int Number { get; set; }
        public bool Flag { get; set; }
    }

    [Fact]
    public void BuildInsert_EntityWithoutPkidOrStringProperty_YieldsEmptyPk_AndNullActionDesc()
    {
        var audit = WriterFor(UserNamed("alice"))
            .BuildInsert("Thing", new KeylessEntity { Number = 5, Flag = true });

        Assert.Equal(string.Empty, audit.PrimaryKeyValues);
        Assert.Null(audit.ActionDesc);
    }
}
