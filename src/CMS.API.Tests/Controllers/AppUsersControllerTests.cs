using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class AppUsersControllerTests
{
    private readonly Mock<IAppUserRepository> _repository = new(MockBehavior.Strict);
    private readonly AppUsersController _controller;

    public AppUsersControllerTests()
    {
        _controller = new AppUsersController(_repository.Object);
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

    private static AppUser Miles() => new()
    {
        Pkid = 2,
        UserId = "miles@uuu.com.tw",
        UserName = "Miles Sun",
        IsActive = false,
        RoleCount = 0
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllUsers()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Helen(), Miles()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<AppUser>>(ok.Value).ToList();
        Assert.Equal(2, users.Count);
        Assert.Equal("helen", users[0].UserId);
        Assert.Equal(2, users[0].RoleCount);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new AppUserQuery { Keyword = "helen" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Helen()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<AppUser>>(ok.Value).ToList();
        Assert.Single(users);
        Assert.Equal("helen", users[0].UserId);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_FiltersByActiveFlag()
    {
        var query = new AppUserQuery { IsActive = false };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Miles()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsAssignableFrom<IEnumerable<AppUser>>(ok.Value).ToList();
        Assert.Single(users);
        Assert.False(users[0].IsActive);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<AppUserQuery>())).ReturnsAsync([Helen(), Miles()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<AppUser>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingUser_ReturnsUserWithRoles()
    {
        var helen = Helen();
        helen.Roles = [new AppRoleLookup { RoleId = "Admin", RoleName = "Administrator", PermissionLevel = 1 }];
        _repository.Setup(r => r.GetByIdAsync("helen")).ReturnsAsync(helen);

        var result = await _controller.GetById("helen");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var user = Assert.IsType<AppUser>(ok.Value);
        Assert.Equal("Helen Chen", user.UserName);
        Assert.Single(user.Roles);
        Assert.Equal("Administrator (Admin)", user.Roles[0].Label);
    }

    [Fact]
    public async Task GetById_MissingUser_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync("nope")).ReturnsAsync((AppUser?)null);

        var result = await _controller.GetById("nope");

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewUser_Returns201WithLocation()
    {
        var request = new AppUserRequest
        {
            UserId = "editor",
            UserName = "Ed Itor",
            IsActive = true,
            Roles = ["Admin"]
        };
        var created = new AppUser { Pkid = 3, UserId = "editor", UserName = "Ed Itor", IsActive = true };

        _repository.Setup(r => r.ExistsAsync("editor")).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(AppUsersController.GetById), createdAt.ActionName);
        Assert.Equal("editor", createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicateUserId_Returns409AndDoesNotInsert()
    {
        var request = new AppUserRequest { UserId = "helen", UserName = "Helen Chen" };
        _repository.Setup(r => r.ExistsAsync("helen")).ReturnsAsync(true);

        var result = await _controller.Create(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Duplicate UserId", problem.Title);
        _repository.Verify(r => r.CreateAsync(It.IsAny<AppUserRequest>()), Times.Never);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingUser_ReturnsUpdatedUser()
    {
        var request = new AppUserRequest
        {
            UserId = "helen",
            UserName = "Helen C.",
            IsActive = false,
            Roles = ["Admin", "User"]
        };
        var updated = new AppUser
        {
            Pkid = 1,
            UserId = "helen",
            UserName = "Helen C.",
            IsActive = false,
            RoleCount = 2
        };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var user = Assert.IsType<AppUser>(ok.Value);
        Assert.Equal("Helen C.", user.UserName);
        Assert.False(user.IsActive);
        Assert.Equal(2, user.RoleCount);
    }

    [Fact]
    public async Task Update_MissingUser_ReturnsNotFound()
    {
        var request = new AppUserRequest { UserId = "ghost", UserName = "Ghost" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((AppUser?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_ExistingUser_Returns204()
    {
        _repository.Setup(r => r.DeleteAsync("editor")).ReturnsAsync(true);

        var result = await _controller.Delete("editor");

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_MissingUser_ReturnsNotFound()
    {
        _repository.Setup(r => r.DeleteAsync("ghost")).ReturnsAsync(false);

        var result = await _controller.Delete("ghost");

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- Reset password ----------

    [Fact]
    public async Task ResetPassword_ExistingUser_Returns204()
    {
        _repository.Setup(r => r.ResetPasswordAsync("helen")).ReturnsAsync(true);

        var result = await _controller.ResetPassword("helen");

        Assert.IsType<NoContentResult>(result);
        _repository.Verify(r => r.ResetPasswordAsync("helen"), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_MissingUser_ReturnsNotFound()
    {
        _repository.Setup(r => r.ResetPasswordAsync("ghost")).ReturnsAsync(false);

        var result = await _controller.ResetPassword("ghost");

        Assert.IsType<NotFoundResult>(result);
    }
}
