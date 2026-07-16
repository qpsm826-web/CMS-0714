using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the Row Audit HTTP surface: filtering by tableName + pkid, newest first.</summary>
public class RowAuditEndpointTests : IClassFixture<AppRoleApiFactory>, IClassFixture<SecuredApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;
    private readonly HttpClient _securedClient;

    public RowAuditEndpointTests(AppRoleApiFactory factory, SecuredApiFactory secured)
    {
        _factory = factory;
        _factory.RowAudits.Reset();
        _client = factory.CreateClient();
        // The secured factory keeps the real "require authenticated user" fallback policy intact.
        _securedClient = secured.CreateClient();
    }

    [Fact]
    public async Task GetRowAudit_FiltersByTableNameAndPkid_AndReturnsRowsNewestFirst()
    {
        string? tableName = null;
        string? pkid = null;

        // The repository returns newest-first; the endpoint must preserve that order.
        _factory.RowAudits
            .Setup(r => r.GetForRecordAsync(It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string>((t, p) => { tableName = t; pkid = p; })
            .ReturnsAsync(
            [
                new RowAuditEntry { DateTime = new DateTime(2026, 6, 4, 14, 30, 0), UserName = "alice", ActionType = "Update", ActionDesc = "Title, DisplayOrder" },
                new RowAuditEntry { DateTime = new DateTime(2026, 6, 3, 9, 0, 0), UserName = "bob", ActionType = "Insert", ActionDesc = "C# Basics" },
            ]);

        var response = await _client.GetAsync("/api/rowaudit?tableName=Course&pkid=123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Filter arguments reached the repository.
        Assert.Equal("Course", tableName);
        Assert.Equal("123", pkid);

        var entries = await response.Content.ReadFromJsonAsync<List<RowAuditEntry>>();
        Assert.NotNull(entries);
        Assert.Equal(2, entries!.Count);

        // Newest first: the 2026-06-04 Update precedes the 2026-06-03 Insert.
        Assert.Equal("Update", entries[0].ActionType);
        Assert.Equal("alice", entries[0].UserName);
        Assert.Equal("Title, DisplayOrder", entries[0].ActionDesc);
        Assert.Equal("Insert", entries[1].ActionType);
        Assert.True(entries[0].DateTime > entries[1].DateTime);
    }

    [Fact]
    public async Task GetRowAudit_NoHistory_Returns200WithEmptyList()
    {
        _factory.RowAudits
            .Setup(r => r.GetForRecordAsync("Partner", "7"))
            .ReturnsAsync([]);

        var response = await _client.GetAsync("/api/rowaudit?tableName=Partner&pkid=7");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<List<RowAuditEntry>>();
        Assert.NotNull(entries);
        Assert.Empty(entries!);
    }

    [Fact]
    public async Task GetRowAudit_MissingTableName_Returns400_AndNeverQueries()
    {
        var response = await _client.GetAsync("/api/rowaudit?pkid=123");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _factory.RowAudits.Verify(r => r.GetForRecordAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetRowAudit_Unauthenticated_Returns401()
    {
        // RowAuditController carries no [Authorize] of its own; the global fallback policy must
        // still reject a tokenless request before the controller (and its data access) runs.
        var response = await _securedClient.GetAsync("/api/rowaudit?tableName=Course&pkid=1");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
