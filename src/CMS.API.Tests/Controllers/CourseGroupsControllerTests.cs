using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class CourseGroupsControllerTests
{
    private readonly Mock<ICourseGroupRepository> _repository = new(MockBehavior.Strict);
    private readonly CourseGroupsController _controller;

    public CourseGroupsControllerTests()
    {
        _controller = new CourseGroupsController(_repository.Object);
    }

    private static CourseGroup Certification() => new()
    {
        Pkid = 1,
        Description = "認證班"
    };

    private static CourseGroup SkillTraining() => new()
    {
        Pkid = 2,
        Description = "養成班"
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllCourseGroups()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Certification(), SkillTraining()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courseGroups = Assert.IsAssignableFrom<IEnumerable<CourseGroup>>(ok.Value).ToList();
        Assert.Equal(2, courseGroups.Count);
        Assert.Equal(1, courseGroups[0].Pkid);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new CourseGroupQuery { Keyword = "認證" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Certification()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courseGroups = Assert.IsAssignableFrom<IEnumerable<CourseGroup>>(ok.Value).ToList();
        Assert.Single(courseGroups);
        Assert.Equal("認證班", courseGroups[0].Description);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<CourseGroupQuery>())).ReturnsAsync([Certification(), SkillTraining()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<CourseGroup>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingCourseGroup_ReturnsCourseGroup()
    {
        _repository.Setup(r => r.GetByIdAsync((short)1)).ReturnsAsync(Certification());

        var result = await _controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courseGroup = Assert.IsType<CourseGroup>(ok.Value);
        Assert.Equal("認證班", courseGroup.Description);
    }

    [Fact]
    public async Task GetById_MissingCourseGroup_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync((short)99)).ReturnsAsync((CourseGroup?)null);

        var result = await _controller.GetById(99);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewCourseGroup_Returns201WithLocation_AndServerGeneratedPkid()
    {
        var request = new CourseGroupRequest
        {
            Pkid = 0,
            Description = "養成班"
        };
        var created = SkillTraining();

        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CourseGroupsController.GetById), createdAt.ActionName);
        Assert.Equal((short)2, createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingCourseGroup_ReturnsUpdatedCourseGroup()
    {
        var request = new CourseGroupRequest { Pkid = 1, Description = "認證班（修改）" };
        var updated = new CourseGroup { Pkid = 1, Description = "認證班（修改）" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courseGroup = Assert.IsType<CourseGroup>(ok.Value);
        Assert.Equal("認證班（修改）", courseGroup.Description);
    }

    [Fact]
    public async Task Update_MissingCourseGroup_ReturnsNotFound()
    {
        var request = new CourseGroupRequest { Pkid = 99, Description = "Ghost" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((CourseGroup?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UnusedCourseGroup_Returns204()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)2)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((short)2)).ReturnsAsync(true);

        var result = await _controller.Delete(2);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_CourseGroupWithDependents_Returns409()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)1)).ReturnsAsync(5);

        var result = await _controller.Delete(1);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("CourseGroup in use", problem.Title);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<short>()), Times.Never);
    }

    [Fact]
    public async Task Delete_MissingCourseGroup_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)99)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((short)99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
