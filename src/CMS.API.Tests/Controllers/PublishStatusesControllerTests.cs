using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class PublishStatusesControllerTests
{
    private readonly Mock<IPublishStatusRepository> _repository = new(MockBehavior.Strict);
    private readonly PublishStatusesController _controller;

    public PublishStatusesControllerTests()
    {
        _controller = new PublishStatusesController(_repository.Object);
    }

    private static PublishStatus Draft() => new()
    {
        Pkid = 1,
        Description = "草稿",
        IsDraft = true,
        IsPublished = false,
        IsDiscontinued = false
    };

    private static PublishStatus Published() => new()
    {
        Pkid = 2,
        Description = "已發布",
        IsDraft = false,
        IsPublished = true,
        IsDiscontinued = false
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllStatuses()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Draft(), Published()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var statuses = Assert.IsAssignableFrom<IEnumerable<PublishStatus>>(ok.Value).ToList();
        Assert.Equal(2, statuses.Count);
        Assert.Equal(1, statuses[0].Pkid);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new PublishStatusQuery { Keyword = "草稿" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Draft()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var statuses = Assert.IsAssignableFrom<IEnumerable<PublishStatus>>(ok.Value).ToList();
        Assert.Single(statuses);
        Assert.Equal("草稿", statuses[0].Description);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_FiltersByIsPublished()
    {
        var query = new PublishStatusQuery { IsPublished = true };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Published()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var statuses = Assert.IsAssignableFrom<IEnumerable<PublishStatus>>(ok.Value).ToList();
        Assert.Single(statuses);
        Assert.True(statuses[0].IsPublished);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<PublishStatusQuery>())).ReturnsAsync([Draft(), Published()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<PublishStatus>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingStatus_ReturnsStatus()
    {
        _repository.Setup(r => r.GetByIdAsync((byte)1)).ReturnsAsync(Draft());

        var result = await _controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var status = Assert.IsType<PublishStatus>(ok.Value);
        Assert.Equal("草稿", status.Description);
    }

    [Fact]
    public async Task GetById_MissingStatus_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync((byte)99)).ReturnsAsync((PublishStatus?)null);

        var result = await _controller.GetById(99);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewStatus_Returns201WithLocation()
    {
        var request = new PublishStatusRequest { Pkid = 3, Description = "已停用", IsDiscontinued = true };
        var created = new PublishStatus { Pkid = 3, Description = "已停用", IsDiscontinued = true };

        _repository.Setup(r => r.ExistsAsync((byte)3)).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(PublishStatusesController.GetById), createdAt.ActionName);
        Assert.Equal((byte)3, createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicatePkid_Returns409AndDoesNotInsert()
    {
        var request = new PublishStatusRequest { Pkid = 1, Description = "草稿" };
        _repository.Setup(r => r.ExistsAsync((byte)1)).ReturnsAsync(true);

        var result = await _controller.Create(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Duplicate Pkid", problem.Title);
        _repository.Verify(r => r.CreateAsync(It.IsAny<PublishStatusRequest>()), Times.Never);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingStatus_ReturnsUpdatedStatus()
    {
        var request = new PublishStatusRequest { Pkid = 1, Description = "草稿（修改）", IsDraft = true };
        var updated = new PublishStatus { Pkid = 1, Description = "草稿（修改）", IsDraft = true };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var status = Assert.IsType<PublishStatus>(ok.Value);
        Assert.Equal("草稿（修改）", status.Description);
    }

    [Fact]
    public async Task Update_MissingStatus_ReturnsNotFound()
    {
        var request = new PublishStatusRequest { Pkid = 99, Description = "Ghost" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((PublishStatus?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UnusedStatus_Returns204()
    {
        _repository.Setup(r => r.GetDependentCountAsync((byte)3)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((byte)3)).ReturnsAsync(true);

        var result = await _controller.Delete(3);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_StatusWithDependents_Returns409()
    {
        _repository.Setup(r => r.GetDependentCountAsync((byte)1)).ReturnsAsync(5);

        var result = await _controller.Delete(1);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("PublishStatus in use", problem.Title);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<byte>()), Times.Never);
    }

    [Fact]
    public async Task Delete_MissingStatus_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetDependentCountAsync((byte)99)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((byte)99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
