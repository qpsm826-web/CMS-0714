using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the AppRole HTTP surface: routes, verbs, payloads, status codes.</summary>
public class AppRolesEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public AppRolesEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.AppRoles.Reset();
        _client = factory.CreateClient();
    }

    private static AppRole Admin() => new()
    {
        Pkid = 1,
        RoleId = "Admin",
        RoleName = "Administrator",
        PermissionLevel = 1,
        Description = "系統管理員",
        UserCount = 3
    };

    [Fact]
    public async Task GetApproles_Returns200WithList()
    {
        _factory.AppRoles.Setup(r => r.GetAllAsync()).ReturnsAsync([Admin()]);

        var response = await _client.GetAsync("/api/approles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content.ReadFromJsonAsync<List<AppRole>>();
        Assert.NotNull(roles);
        var role = Assert.Single(roles);
        Assert.Equal("Admin", role.RoleId);
        Assert.Equal(3, role.UserCount);
    }

    [Fact]
    public async Task PostApprolesQuery_SendsKeywordFilter_Returns200()
    {
        AppRoleQuery? received = null;
        _factory.AppRoles
            .Setup(r => r.QueryAsync(It.IsAny<AppRoleQuery>()))
            .Callback<AppRoleQuery>(q => received = q)
            .ReturnsAsync([Admin()]);

        var response = await _client.PostAsJsonAsync(
            "/api/approles/query",
            new AppRoleQuery { Keyword = "管理", PermissionLevelFrom = 1, PermissionLevelTo = 10 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content.ReadFromJsonAsync<List<AppRole>>();
        Assert.Single(roles!);

        Assert.NotNull(received);
        Assert.Equal("管理", received!.Keyword);
        Assert.Equal(1, received.PermissionLevelFrom);
        Assert.Equal(10, received.PermissionLevelTo);
    }

    [Fact]
    public async Task GetApproleById_Existing_Returns200WithUsers()
    {
        var admin = Admin();
        admin.Users = [new AppUserLookup { UserId = "miles@uuu.com.tw", UserName = "Miles Sun", IsActive = true }];
        _factory.AppRoles.Setup(r => r.GetByIdAsync("Admin")).ReturnsAsync(admin);

        var response = await _client.GetAsync("/api/approles/Admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await response.Content.ReadFromJsonAsync<AppRole>();
        Assert.Equal("Administrator", role!.RoleName);
        Assert.Single(role.Users);
        Assert.Equal("Miles Sun", role.Users[0].UserName);
    }

    [Fact]
    public async Task GetApproleById_UrlEncodedStringPk_IsDecodedBeforeLookup()
    {
        _factory.AppRoles.Setup(r => r.GetByIdAsync("Power User")).ReturnsAsync(new AppRole
        {
            Pkid = 4,
            RoleId = "Power User",
            RoleName = "Power User"
        });

        var response = await _client.GetAsync("/api/approles/Power%20User");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _factory.AppRoles.Verify(r => r.GetByIdAsync("Power User"), Times.Once);
    }

    [Fact]
    public async Task GetApproleById_Missing_Returns404()
    {
        _factory.AppRoles.Setup(r => r.GetByIdAsync("Ghost")).ReturnsAsync((AppRole?)null);

        var response = await _client.GetAsync("/api/approles/Ghost");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostApproles_Valid_Returns201WithLocationHeader()
    {
        _factory.AppRoles.Setup(r => r.ExistsAsync("Editor")).ReturnsAsync(false);
        _factory.AppRoles
            .Setup(r => r.CreateAsync(It.IsAny<AppRoleRequest>()))
            .ReturnsAsync(new AppRole { Pkid = 3, RoleId = "Editor", RoleName = "Editor", PermissionLevel = 50 });

        var response = await _client.PostAsJsonAsync("/api/approles", new AppRoleRequest
        {
            RoleId = "Editor",
            RoleName = "Editor",
            PermissionLevel = 50,
            Description = "編輯",
            Users = ["helen"]
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/approles/Editor", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<AppRole>();
        Assert.Equal("Editor", created!.RoleId);
    }

    [Fact]
    public async Task PostApproles_PersistsSelectedUsers()
    {
        AppRoleRequest? received = null;
        _factory.AppRoles.Setup(r => r.ExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _factory.AppRoles
            .Setup(r => r.CreateAsync(It.IsAny<AppRoleRequest>()))
            .Callback<AppRoleRequest>(req => received = req)
            .ReturnsAsync(new AppRole { RoleId = "Editor", RoleName = "Editor" });

        await _client.PostAsJsonAsync("/api/approles", new AppRoleRequest
        {
            RoleId = "Editor",
            RoleName = "Editor",
            Users = ["helen", "Jenny_Tsao"]
        });

        Assert.NotNull(received);
        Assert.Equal(["helen", "Jenny_Tsao"], received!.Users);
    }

    [Fact]
    public async Task PostApproles_DuplicateRoleId_Returns409()
    {
        _factory.AppRoles.Setup(r => r.ExistsAsync("Admin")).ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync("/api/approles", new AppRoleRequest
        {
            RoleId = "Admin",
            RoleName = "Administrator"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        _factory.AppRoles.Verify(r => r.CreateAsync(It.IsAny<AppRoleRequest>()), Times.Never);
    }

    [Fact]
    public async Task PostApproles_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/approles", new { roleId = "", roleName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutApproles_TakesPkidFromBody_Returns200()
    {
        AppRoleRequest? received = null;
        _factory.AppRoles
            .Setup(r => r.UpdateAsync(It.IsAny<AppRoleRequest>()))
            .Callback<AppRoleRequest>(req => received = req)
            .ReturnsAsync(new AppRole
            {
                Pkid = 1,
                RoleId = "Admin",
                RoleName = "Administrator v2",
                PermissionLevel = 1,
                UserCount = 2
            });

        var response = await _client.PutAsJsonAsync("/api/approles", new AppRoleRequest
        {
            RoleId = "Admin",
            RoleName = "Administrator v2",
            PermissionLevel = 1,
            Description = "系統管理員",
            Users = ["helen", "Jenny_Tsao"]
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AppRole>();
        Assert.Equal("Administrator v2", updated!.RoleName);

        Assert.NotNull(received);
        Assert.Equal("Admin", received!.RoleId);
        Assert.Equal(2, received.Users.Count);
    }

    [Fact]
    public async Task PutApproles_MissingRole_Returns404()
    {
        _factory.AppRoles
            .Setup(r => r.UpdateAsync(It.IsAny<AppRoleRequest>()))
            .ReturnsAsync((AppRole?)null);

        var response = await _client.PutAsJsonAsync("/api/approles", new AppRoleRequest
        {
            RoleId = "Ghost",
            RoleName = "Ghost"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteApprole_RoleWithUsers_Returns409()
    {
        _factory.AppRoles.Setup(r => r.GetUserCountAsync("Admin")).ReturnsAsync(3);

        var response = await _client.DeleteAsync("/api/approles/Admin");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteApprole_UnusedRole_Returns204()
    {
        _factory.AppRoles.Setup(r => r.GetUserCountAsync("Editor")).ReturnsAsync(0);
        _factory.AppRoles.Setup(r => r.DeleteAsync("Editor")).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/approles/Editor");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupAppUsers_Returns200WithUsers()
    {
        _factory.Lookups.Setup(r => r.GetAppUsersAsync()).ReturnsAsync([
            new AppUserLookup { UserId = "helen", UserName = "helen", IsActive = true }
        ]);

        var response = await _client.GetAsync("/api/lookups/appusers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<List<AppUserLookup>>();
        Assert.Single(users!);
        Assert.Equal("helen", users![0].UserId);
    }
}
