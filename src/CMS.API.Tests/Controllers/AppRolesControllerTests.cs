using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class AppRolesControllerTests
{
    private readonly Mock<IAppRoleRepository> _repository = new(MockBehavior.Strict);
    private readonly AppRolesController _controller;

    public AppRolesControllerTests()
    {
        _controller = new AppRolesController(_repository.Object);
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

    private static AppRole User() => new()
    {
        Pkid = 2,
        RoleId = "User",
        RoleName = "User",
        PermissionLevel = 100,
        Description = "一般使用者",
        UserCount = 9
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllRoles()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Admin(), User()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var roles = Assert.IsAssignableFrom<IEnumerable<AppRole>>(ok.Value).ToList();
        Assert.Equal(2, roles.Count);
        Assert.Equal("Admin", roles[0].RoleId);
        Assert.Equal(3, roles[0].UserCount);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new AppRoleQuery { Keyword = "admin" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Admin()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var roles = Assert.IsAssignableFrom<IEnumerable<AppRole>>(ok.Value).ToList();
        Assert.Single(roles);
        Assert.Equal("Admin", roles[0].RoleId);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_FiltersByPermissionLevelRange()
    {
        var query = new AppRoleQuery { PermissionLevelFrom = 50, PermissionLevelTo = 200 };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([User()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var roles = Assert.IsAssignableFrom<IEnumerable<AppRole>>(ok.Value).ToList();
        Assert.Single(roles);
        Assert.Equal(100, roles[0].PermissionLevel);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<AppRoleQuery>())).ReturnsAsync([Admin(), User()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<AppRole>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingRole_ReturnsRoleWithUsers()
    {
        var admin = Admin();
        admin.Users = [new AppUserLookup { UserId = "helen", UserName = "helen", IsActive = true }];
        _repository.Setup(r => r.GetByIdAsync("Admin")).ReturnsAsync(admin);

        var result = await _controller.GetById("Admin");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var role = Assert.IsType<AppRole>(ok.Value);
        Assert.Equal("Administrator", role.RoleName);
        Assert.Single(role.Users);
        Assert.Equal("helen (helen)", role.Users[0].Label);
    }

    [Fact]
    public async Task GetById_MissingRole_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync("Nope")).ReturnsAsync((AppRole?)null);

        var result = await _controller.GetById("Nope");

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewRole_Returns201WithLocation()
    {
        var request = new AppRoleRequest
        {
            RoleId = "Editor",
            RoleName = "Editor",
            PermissionLevel = 50,
            Description = "編輯",
            Users = ["helen"]
        };
        var created = new AppRole { Pkid = 3, RoleId = "Editor", RoleName = "Editor", PermissionLevel = 50 };

        _repository.Setup(r => r.ExistsAsync("Editor")).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(AppRolesController.GetById), createdAt.ActionName);
        Assert.Equal("Editor", createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicateRoleId_Returns409AndDoesNotInsert()
    {
        var request = new AppRoleRequest { RoleId = "Admin", RoleName = "Administrator" };
        _repository.Setup(r => r.ExistsAsync("Admin")).ReturnsAsync(true);

        var result = await _controller.Create(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Duplicate RoleId", problem.Title);
        _repository.Verify(r => r.CreateAsync(It.IsAny<AppRoleRequest>()), Times.Never);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingRole_ReturnsUpdatedRole()
    {
        var request = new AppRoleRequest
        {
            RoleId = "Admin",
            RoleName = "Administrator v2",
            PermissionLevel = 1,
            Description = "系統管理員",
            Users = ["helen", "Jenny_Tsao"]
        };
        var updated = new AppRole
        {
            Pkid = 1,
            RoleId = "Admin",
            RoleName = "Administrator v2",
            PermissionLevel = 1,
            UserCount = 2
        };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var role = Assert.IsType<AppRole>(ok.Value);
        Assert.Equal("Administrator v2", role.RoleName);
        Assert.Equal(2, role.UserCount);
    }

    [Fact]
    public async Task Update_MissingRole_ReturnsNotFound()
    {
        var request = new AppRoleRequest { RoleId = "Ghost", RoleName = "Ghost" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((AppRole?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UnusedRole_Returns204()
    {
        _repository.Setup(r => r.GetUserCountAsync("Editor")).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync("Editor")).ReturnsAsync(true);

        var result = await _controller.Delete("Editor");

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_RoleWithUsers_Returns409()
    {
        _repository.Setup(r => r.GetUserCountAsync("Admin")).ReturnsAsync(3);

        var result = await _controller.Delete("Admin");

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Role in use", problem.Title);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Delete_MissingRole_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetUserCountAsync("Ghost")).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync("Ghost")).ReturnsAsync(false);

        var result = await _controller.Delete("Ghost");

        Assert.IsType<NotFoundResult>(result);
    }
}
