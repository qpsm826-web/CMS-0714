using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CMS.API.Tests.Controllers;

public class CoursesControllerTests
{
    private readonly Mock<ICourseRepository> _repository = new(MockBehavior.Strict);
    private readonly CoursesController _controller;

    public CoursesControllerTests()
    {
        _controller = new CoursesController(_repository.Object, NullLogger<CoursesController>.Instance);
    }

    private static Course AlphaCourse() => new()
    {
        Pkid = 1,
        Title = "Alpha 課程",
        CourseId = "C001",
        ProdCourseId = "P001",
        FriendlyUrl = "alpha-course",
        DisplayOrder = 1,
        PartnerPkid = 10,
        CourseGroupPkid = 20,
        PublishStatusPkid = 1,
        ScheduleOn = new DateOnly(2026, 1, 1),
        ScheduleOff = new DateOnly(2036, 1, 1),
        Hour = 8,
        ListPrice = 10000,
        LearningCredit = 1.5m,
        CanRepeat = false,
        Partner = new PartnerLookup { Pkid = 10, Name = "Acme" },
        CourseGroup = new CourseGroupLookup { Pkid = 20, Description = "認證班" },
        PublishStatus = new PublishStatusLookup { Pkid = 1, Description = "已發布" },
    };

    private static Course BetaCourse() => new()
    {
        Pkid = 2,
        Title = "Beta 課程",
        CourseId = "C002",
        ProdCourseId = "P002",
        FriendlyUrl = "beta-course",
        DisplayOrder = 2,
        PartnerPkid = 10,
        CourseGroupPkid = null,
        PublishStatusPkid = 2,
        ScheduleOn = new DateOnly(2026, 2, 1),
        ScheduleOff = new DateOnly(2036, 2, 1),
        Hour = 16,
        ListPrice = 20000,
        LearningCredit = 2.0m,
        CanRepeat = true,
        Partner = new PartnerLookup { Pkid = 10, Name = "Acme" },
        CourseGroup = null,
        PublishStatus = new PublishStatusLookup { Pkid = 2, Description = "草稿" },
    };

    [Fact]
    public async Task GetPdf_Existing_ReturnsPdfFileWithFilename()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(AlphaCourse());

        var result = await _controller.GetPdf(1);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.True(file.FileContents.Length > 1024);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(file.FileContents, 0, 5));
        Assert.StartsWith("課程簡介-C001-", file.FileDownloadName);
        Assert.EndsWith(".pdf", file.FileDownloadName);
    }

    [Fact]
    public async Task GetPdf_Missing_Returns404()
    {
        _repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);

        var result = await _controller.GetPdf(99);

        Assert.IsType<NotFoundResult>(result);
    }

    private static CourseRequest AlphaRequest() => new()
    {
        Pkid = 0,
        Title = "Alpha 課程",
        CourseId = "C001",
        ProdCourseId = "P001",
        FriendlyUrl = "alpha-course",
        DisplayOrder = 1,
        PartnerPkid = 10,
        CourseGroupPkid = 20,
        PublishStatusPkid = 1,
        ScheduleOn = new DateOnly(2026, 1, 1),
        ScheduleOff = new DateOnly(2036, 1, 1),
        Hour = 8,
        ListPrice = 10000,
        LearningCredit = 1.5m,
        CanRepeat = false,
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllCourses()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([AlphaCourse(), BetaCourse()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courses = Assert.IsAssignableFrom<IEnumerable<Course>>(ok.Value).ToList();
        Assert.Equal(2, courses.Count);
        Assert.Equal(1, courses[0].Pkid);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new CourseQuery { Keyword = "Alpha" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([AlphaCourse()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var courses = Assert.IsAssignableFrom<IEnumerable<Course>>(ok.Value).ToList();
        Assert.Single(courses);
        Assert.Equal("Alpha 課程", courses[0].Title);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<CourseQuery>())).ReturnsAsync([AlphaCourse(), BetaCourse()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<Course>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingCourse_ReturnsCourse()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(AlphaCourse());

        var result = await _controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var course = Assert.IsType<Course>(ok.Value);
        Assert.Equal("Alpha 課程", course.Title);
    }

    [Fact]
    public async Task GetById_MissingCourse_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);

        var result = await _controller.GetById(99);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewCourse_Returns201WithLocation_AndServerGeneratedPkid()
    {
        var request = AlphaRequest();
        var created = AlphaCourse();

        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CoursesController.GetById), createdAt.ActionName);
        Assert.Equal(1, createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingCourse_ReturnsUpdatedCourse()
    {
        var request = AlphaRequest();
        request.Pkid = 1;
        request.Title = "Alpha 課程（修改）";
        var updated = AlphaCourse();
        updated.Title = "Alpha 課程（修改）";

        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var course = Assert.IsType<Course>(ok.Value);
        Assert.Equal("Alpha 課程（修改）", course.Title);
    }

    [Fact]
    public async Task Update_MissingCourse_ReturnsNotFound()
    {
        var request = AlphaRequest();
        request.Pkid = 99;
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((Course?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UnusedCourse_Returns204()
    {
        _repository.Setup(r => r.GetDependentCountAsync(2)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync(2)).ReturnsAsync(true);

        var result = await _controller.Delete(2);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_CourseWithDependents_Returns409()
    {
        _repository.Setup(r => r.GetDependentCountAsync(1)).ReturnsAsync(3);

        var result = await _controller.Delete(1);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Course in use", problem.Title);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Delete_MissingCourse_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetDependentCountAsync(99)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
