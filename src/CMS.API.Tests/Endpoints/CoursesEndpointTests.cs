using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the Course HTTP surface: routes, verbs, payloads, status codes.</summary>
public class CoursesEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public CoursesEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.Courses.Reset();
        _client = factory.CreateClient();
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

    [Fact]
    public async Task GetCourses_Returns200WithList()
    {
        _factory.Courses.Setup(r => r.GetAllAsync()).ReturnsAsync([AlphaCourse()]);

        var response = await _client.GetAsync("/api/courses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courses = await response.Content.ReadFromJsonAsync<List<Course>>();
        Assert.NotNull(courses);
        var course = Assert.Single(courses);
        Assert.Equal(1, course.Pkid);
    }

    [Fact]
    public async Task PostCoursesQuery_SendsKeywordFilter_Returns200()
    {
        CourseQuery? received = null;
        _factory.Courses
            .Setup(r => r.QueryAsync(It.IsAny<CourseQuery>()))
            .Callback<CourseQuery>(q => received = q)
            .ReturnsAsync([AlphaCourse()]);

        var response = await _client.PostAsJsonAsync(
            "/api/courses/query",
            new CourseQuery { Keyword = "Alpha" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courses = await response.Content.ReadFromJsonAsync<List<Course>>();
        Assert.Single(courses!);

        Assert.NotNull(received);
        Assert.Equal("Alpha", received!.Keyword);
    }

    [Fact]
    public async Task GetCourseById_Existing_Returns200()
    {
        _factory.Courses.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(AlphaCourse());

        var response = await _client.GetAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var course = await response.Content.ReadFromJsonAsync<Course>();
        Assert.Equal("Alpha 課程", course!.Title);
    }

    [Fact]
    public async Task GetCourseById_Missing_Returns404()
    {
        _factory.Courses.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);

        var response = await _client.GetAsync("/api/courses/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCoursePdf_Existing_Returns200ApplicationPdfWithBody()
    {
        _factory.Courses.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(AlphaCourse());

        var response = await _client.GetAsync("/api/courses/1/pdf");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1024);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task GetCoursePdf_Missing_Returns404()
    {
        _factory.Courses.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);

        var response = await _client.GetAsync("/api/courses/99/pdf");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostCourses_Valid_Returns201WithLocationHeader_AndServerGeneratedPkid()
    {
        _factory.Courses
            .Setup(r => r.CreateAsync(It.IsAny<CourseRequest>()))
            .ReturnsAsync(AlphaCourse());

        var response = await _client.PostAsJsonAsync("/api/courses", AlphaRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/courses/1", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<Course>();
        Assert.Equal(1, created!.Pkid);
    }

    [Fact]
    public async Task PostCourses_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/courses", new { title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutCourses_TakesPkidFromBody_Returns200()
    {
        CourseRequest? received = null;
        var updated = AlphaCourse();
        updated.Title = "Alpha 課程（修改）";

        _factory.Courses
            .Setup(r => r.UpdateAsync(It.IsAny<CourseRequest>()))
            .Callback<CourseRequest>(req => received = req)
            .ReturnsAsync(updated);

        var request = AlphaRequest();
        request.Pkid = 1;
        request.Title = "Alpha 課程（修改）";

        var response = await _client.PutAsJsonAsync("/api/courses", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Course>();
        Assert.Equal("Alpha 課程（修改）", body!.Title);

        Assert.NotNull(received);
        Assert.Equal(1, received!.Pkid);
    }

    [Fact]
    public async Task PutCourses_MissingCourse_Returns404()
    {
        _factory.Courses
            .Setup(r => r.UpdateAsync(It.IsAny<CourseRequest>()))
            .ReturnsAsync((Course?)null);

        var request = AlphaRequest();
        request.Pkid = 99;

        var response = await _client.PutAsJsonAsync("/api/courses", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCourse_WithDependents_Returns409()
    {
        _factory.Courses.Setup(r => r.GetDependentCountAsync(1)).ReturnsAsync(3);

        var response = await _client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCourse_Unused_Returns204()
    {
        _factory.Courses.Setup(r => r.GetDependentCountAsync(2)).ReturnsAsync(0);
        _factory.Courses.Setup(r => r.DeleteAsync(2)).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/courses/2");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupCertifications_Returns200WithCertifications()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetCertificationsAsync()).ReturnsAsync([
            new CertificationLookup { Pkid = 1, Title = "MCSA", PartnerPkid = 10 }
        ]);

        var response = await _client.GetAsync("/api/lookups/certifications");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var certifications = await response.Content.ReadFromJsonAsync<List<CertificationLookup>>();
        Assert.Single(certifications!);
        Assert.Equal("MCSA", certifications![0].Title);
    }

    [Fact]
    public async Task GetLookupJobCategories_Returns200WithJobCategories()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetJobCategoriesAsync()).ReturnsAsync([
            new JobCategoryLookup { Pkid = 1, Description = "IT 管理" }
        ]);

        var response = await _client.GetAsync("/api/lookups/job-categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var jobCategories = await response.Content.ReadFromJsonAsync<List<JobCategoryLookup>>();
        Assert.Single(jobCategories!);
        Assert.Equal("IT 管理", jobCategories![0].Description);
    }

    [Fact]
    public async Task GetLookupCourses_Returns200WithCourses()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetCoursesAsync()).ReturnsAsync([
            new CourseLookup { Pkid = 1, CourseId = "C001", Title = "Alpha 課程" }
        ]);

        var response = await _client.GetAsync("/api/lookups/courses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courses = await response.Content.ReadFromJsonAsync<List<CourseLookup>>();
        Assert.Single(courses!);
        Assert.Equal("C001", courses![0].CourseId);
    }
}
