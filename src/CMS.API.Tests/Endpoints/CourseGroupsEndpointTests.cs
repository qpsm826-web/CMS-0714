using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the CourseGroup HTTP surface: routes, verbs, payloads, status codes.</summary>
public class CourseGroupsEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public CourseGroupsEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.CourseGroups.Reset();
        _client = factory.CreateClient();
    }

    private static CourseGroup Certification() => new()
    {
        Pkid = 1,
        Description = "認證班"
    };

    [Fact]
    public async Task GetCourseGroups_Returns200WithList()
    {
        _factory.CourseGroups.Setup(r => r.GetAllAsync()).ReturnsAsync([Certification()]);

        var response = await _client.GetAsync("/api/course-groups");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courseGroups = await response.Content.ReadFromJsonAsync<List<CourseGroup>>();
        Assert.NotNull(courseGroups);
        var courseGroup = Assert.Single(courseGroups);
        Assert.Equal(1, courseGroup.Pkid);
    }

    [Fact]
    public async Task PostCourseGroupsQuery_SendsKeywordFilter_Returns200()
    {
        CourseGroupQuery? received = null;
        _factory.CourseGroups
            .Setup(r => r.QueryAsync(It.IsAny<CourseGroupQuery>()))
            .Callback<CourseGroupQuery>(q => received = q)
            .ReturnsAsync([Certification()]);

        var response = await _client.PostAsJsonAsync(
            "/api/course-groups/query",
            new CourseGroupQuery { Keyword = "認證" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courseGroups = await response.Content.ReadFromJsonAsync<List<CourseGroup>>();
        Assert.Single(courseGroups!);

        Assert.NotNull(received);
        Assert.Equal("認證", received!.Keyword);
    }

    [Fact]
    public async Task GetCourseGroupById_Existing_Returns200()
    {
        _factory.CourseGroups.Setup(r => r.GetByIdAsync((short)1)).ReturnsAsync(Certification());

        var response = await _client.GetAsync("/api/course-groups/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courseGroup = await response.Content.ReadFromJsonAsync<CourseGroup>();
        Assert.Equal("認證班", courseGroup!.Description);
    }

    [Fact]
    public async Task GetCourseGroupById_Missing_Returns404()
    {
        _factory.CourseGroups.Setup(r => r.GetByIdAsync((short)99)).ReturnsAsync((CourseGroup?)null);

        var response = await _client.GetAsync("/api/course-groups/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostCourseGroups_Valid_Returns201WithLocationHeader_AndServerGeneratedPkid()
    {
        _factory.CourseGroups
            .Setup(r => r.CreateAsync(It.IsAny<CourseGroupRequest>()))
            .ReturnsAsync(new CourseGroup { Pkid = 2, Description = "養成班" });

        var response = await _client.PostAsJsonAsync("/api/course-groups", new CourseGroupRequest
        {
            Description = "養成班"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/course-groups/2", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<CourseGroup>();
        Assert.Equal(2, created!.Pkid);
    }

    [Fact]
    public async Task PostCourseGroups_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/course-groups", new { description = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutCourseGroups_TakesPkidFromBody_Returns200()
    {
        CourseGroupRequest? received = null;
        _factory.CourseGroups
            .Setup(r => r.UpdateAsync(It.IsAny<CourseGroupRequest>()))
            .Callback<CourseGroupRequest>(req => received = req)
            .ReturnsAsync(new CourseGroup { Pkid = 1, Description = "認證班（修改）" });

        var response = await _client.PutAsJsonAsync("/api/course-groups", new CourseGroupRequest
        {
            Pkid = 1,
            Description = "認證班（修改）"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CourseGroup>();
        Assert.Equal("認證班（修改）", updated!.Description);

        Assert.NotNull(received);
        Assert.Equal(1, received!.Pkid);
    }

    [Fact]
    public async Task PutCourseGroups_MissingCourseGroup_Returns404()
    {
        _factory.CourseGroups
            .Setup(r => r.UpdateAsync(It.IsAny<CourseGroupRequest>()))
            .ReturnsAsync((CourseGroup?)null);

        var response = await _client.PutAsJsonAsync("/api/course-groups", new CourseGroupRequest
        {
            Pkid = 99,
            Description = "Ghost"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCourseGroup_WithDependents_Returns409()
    {
        _factory.CourseGroups.Setup(r => r.GetDependentCountAsync((short)1)).ReturnsAsync(5);

        var response = await _client.DeleteAsync("/api/course-groups/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCourseGroup_Unused_Returns204()
    {
        _factory.CourseGroups.Setup(r => r.GetDependentCountAsync((short)2)).ReturnsAsync(0);
        _factory.CourseGroups.Setup(r => r.DeleteAsync((short)2)).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/course-groups/2");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupCourseGroups_Returns200WithCourseGroups()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetCourseGroupsAsync()).ReturnsAsync([
            new CourseGroupLookup { Pkid = 1, Description = "認證班" }
        ]);

        var response = await _client.GetAsync("/api/lookups/course-groups");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var courseGroups = await response.Content.ReadFromJsonAsync<List<CourseGroupLookup>>();
        Assert.Single(courseGroups!);
        Assert.Equal("認證班", courseGroups![0].Description);
    }
}
