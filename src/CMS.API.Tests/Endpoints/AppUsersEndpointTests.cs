using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the AppUser HTTP surface: routes, verbs, payloads, status codes.</summary>
public class AppUsersEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public AppUsersEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.AppUsers.Reset();
        _factory.Lookups.Reset();
        _client = factory.CreateClient();
    }

    private static AppUser Helen() => new()
    {
        Pkid = 1,
        UserId = "helen",
        UserName = "Helen Chen",
        IsActive = true,
        PasswordUpdatedTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        RoleCount = 2
    };

    [Fact]
    public async Task GetAppusers_Returns200WithList()
    {
        _factory.AppUsers.Setup(r => r.GetAllAsync()).ReturnsAsync([Helen()]);

        var response = await _client.GetAsync("/api/appusers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<List<AppUser>>();
        Assert.NotNull(users);
        var user = Assert.Single(users);
        Assert.Equal("helen", user.UserId);
        Assert.Equal(2, user.RoleCount);
    }

    [Fact]
    public async Task PostAppusersQuery_SendsFilters_Returns200()
    {
        AppUserQuery? received = null;
        _factory.AppUsers
            .Setup(r => r.QueryAsync(It.IsAny<AppUserQuery>()))
            .Callback<AppUserQuery>(q => received = q)
            .ReturnsAsync([Helen()]);

        var response = await _client.PostAsJsonAsync(
            "/api/appusers/query",
            new AppUserQuery { Keyword = "helen", IsActive = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<List<AppUser>>();
        Assert.Single(users!);

        Assert.NotNull(received);
        Assert.Equal("helen", received!.Keyword);
        Assert.True(received.IsActive);
    }

    [Fact]
    public async Task GetAppuserById_Existing_Returns200WithRoles()
    {
        var helen = Helen();
        helen.Roles = [new AppRoleLookup { RoleId = "Admin", RoleName = "Administrator", PermissionLevel = 1 }];
        _factory.AppUsers.Setup(r => r.GetByIdAsync("helen")).ReturnsAsync(helen);

        var response = await _client.GetAsync("/api/appusers/helen");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<AppUser>();
        Assert.Equal("Helen Chen", user!.UserName);
        Assert.Single(user.Roles);
        Assert.Equal("Administrator", user.Roles[0].RoleName);
    }

    [Fact]
    public async Task GetAppuserById_NeverExposesPasswordHash()
    {
        _factory.AppUsers.Setup(r => r.GetByIdAsync("helen")).ReturnsAsync(Helen());

        var response = await _client.GetAsync("/api/appusers/helen");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("passwordHash", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAppuserById_UrlEncodedStringPk_IsDecodedBeforeLookup()
    {
        _factory.AppUsers.Setup(r => r.GetByIdAsync("miles@uuu.com.tw")).ReturnsAsync(new AppUser
        {
            Pkid = 2,
            UserId = "miles@uuu.com.tw",
            UserName = "Miles Sun"
        });

        var response = await _client.GetAsync("/api/appusers/miles%40uuu.com.tw");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _factory.AppUsers.Verify(r => r.GetByIdAsync("miles@uuu.com.tw"), Times.Once);
    }

    [Fact]
    public async Task GetAppuserById_Missing_Returns404()
    {
        _factory.AppUsers.Setup(r => r.GetByIdAsync("ghost")).ReturnsAsync((AppUser?)null);

        var response = await _client.GetAsync("/api/appusers/ghost");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostAppusers_Valid_Returns201WithLocationHeader()
    {
        _factory.AppUsers.Setup(r => r.ExistsAsync("editor")).ReturnsAsync(false);
        _factory.AppUsers
            .Setup(r => r.CreateAsync(It.IsAny<AppUserRequest>()))
            .ReturnsAsync(new AppUser { Pkid = 3, UserId = "editor", UserName = "Ed Itor", IsActive = true });

        var response = await _client.PostAsJsonAsync("/api/appusers", new AppUserRequest
        {
            UserId = "editor",
            UserName = "Ed Itor",
            IsActive = true,
            Roles = ["Admin"]
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/appusers/editor", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<AppUser>();
        Assert.Equal("editor", created!.UserId);
    }

    [Fact]
    public async Task PostAppusers_PersistsSelectedRoles()
    {
        AppUserRequest? received = null;
        _factory.AppUsers.Setup(r => r.ExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _factory.AppUsers
            .Setup(r => r.CreateAsync(It.IsAny<AppUserRequest>()))
            .Callback<AppUserRequest>(req => received = req)
            .ReturnsAsync(new AppUser { UserId = "editor", UserName = "Ed Itor" });

        await _client.PostAsJsonAsync("/api/appusers", new AppUserRequest
        {
            UserId = "editor",
            UserName = "Ed Itor",
            Roles = ["Admin", "User"]
        });

        Assert.NotNull(received);
        Assert.Equal(["Admin", "User"], received!.Roles);
    }

    [Fact]
    public async Task PostAppusers_DuplicateUserId_Returns409()
    {
        _factory.AppUsers.Setup(r => r.ExistsAsync("helen")).ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync("/api/appusers", new AppUserRequest
        {
            UserId = "helen",
            UserName = "Helen Chen"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        _factory.AppUsers.Verify(r => r.CreateAsync(It.IsAny<AppUserRequest>()), Times.Never);
    }

    [Fact]
    public async Task PostAppusers_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/appusers", new { userId = "", userName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutAppusers_TakesPkidFromBody_Returns200()
    {
        AppUserRequest? received = null;
        _factory.AppUsers
            .Setup(r => r.UpdateAsync(It.IsAny<AppUserRequest>()))
            .Callback<AppUserRequest>(req => received = req)
            .ReturnsAsync(new AppUser
            {
                Pkid = 1,
                UserId = "helen",
                UserName = "Helen C.",
                IsActive = false,
                RoleCount = 2
            });

        var response = await _client.PutAsJsonAsync("/api/appusers", new AppUserRequest
        {
            UserId = "helen",
            UserName = "Helen C.",
            IsActive = false,
            Roles = ["Admin", "User"]
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AppUser>();
        Assert.Equal("Helen C.", updated!.UserName);

        Assert.NotNull(received);
        Assert.Equal("helen", received!.UserId);
        Assert.Equal(2, received.Roles.Count);
    }

    [Fact]
    public async Task PutAppusers_MissingUser_Returns404()
    {
        _factory.AppUsers
            .Setup(r => r.UpdateAsync(It.IsAny<AppUserRequest>()))
            .ReturnsAsync((AppUser?)null);

        var response = await _client.PutAsJsonAsync("/api/appusers", new AppUserRequest
        {
            UserId = "ghost",
            UserName = "Ghost"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAppuser_Existing_Returns204()
    {
        _factory.AppUsers.Setup(r => r.DeleteAsync("editor")).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/appusers/editor");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAppuser_Missing_Returns404()
    {
        _factory.AppUsers.Setup(r => r.DeleteAsync("ghost")).ReturnsAsync(false);

        var response = await _client.DeleteAsync("/api/appusers/ghost");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostResetPassword_Existing_Returns204()
    {
        _factory.AppUsers.Setup(r => r.ResetPasswordAsync("helen")).ReturnsAsync(true);

        var response = await _client.PostAsync("/api/appusers/helen/reset-password", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        _factory.AppUsers.Verify(r => r.ResetPasswordAsync("helen"), Times.Once);
    }

    [Fact]
    public async Task PostResetPassword_Missing_Returns404()
    {
        _factory.AppUsers.Setup(r => r.ResetPasswordAsync("ghost")).ReturnsAsync(false);

        var response = await _client.PostAsync("/api/appusers/ghost/reset-password", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupApproles_Returns200WithRoles()
    {
        _factory.Lookups.Setup(r => r.GetAppRolesAsync()).ReturnsAsync([
            new AppRoleLookup { RoleId = "Admin", RoleName = "Administrator", PermissionLevel = 1 }
        ]);

        var response = await _client.GetAsync("/api/lookups/approles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var roles = await response.Content.ReadFromJsonAsync<List<AppRoleLookup>>();
        Assert.Single(roles!);
        Assert.Equal("Admin", roles![0].RoleId);
        Assert.Equal("Administrator (Admin)", roles[0].Label);
    }
}
