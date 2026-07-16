using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the PublishStatus HTTP surface: routes, verbs, payloads, status codes.</summary>
public class PublishStatusesEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public PublishStatusesEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.PublishStatuses.Reset();
        _client = factory.CreateClient();
    }

    private static PublishStatus Draft() => new()
    {
        Pkid = 1,
        Description = "草稿",
        IsDraft = true,
        IsPublished = false,
        IsDiscontinued = false
    };

    [Fact]
    public async Task GetPublishStatuses_Returns200WithList()
    {
        _factory.PublishStatuses.Setup(r => r.GetAllAsync()).ReturnsAsync([Draft()]);

        var response = await _client.GetAsync("/api/publishstatuses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statuses = await response.Content.ReadFromJsonAsync<List<PublishStatus>>();
        Assert.NotNull(statuses);
        var status = Assert.Single(statuses);
        Assert.Equal(1, status.Pkid);
    }

    [Fact]
    public async Task PostPublishStatusesQuery_SendsKeywordFilter_Returns200()
    {
        PublishStatusQuery? received = null;
        _factory.PublishStatuses
            .Setup(r => r.QueryAsync(It.IsAny<PublishStatusQuery>()))
            .Callback<PublishStatusQuery>(q => received = q)
            .ReturnsAsync([Draft()]);

        var response = await _client.PostAsJsonAsync(
            "/api/publishstatuses/query",
            new PublishStatusQuery { Keyword = "草稿", IsDraft = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statuses = await response.Content.ReadFromJsonAsync<List<PublishStatus>>();
        Assert.Single(statuses!);

        Assert.NotNull(received);
        Assert.Equal("草稿", received!.Keyword);
        Assert.True(received.IsDraft);
    }

    [Fact]
    public async Task GetPublishStatusById_Existing_Returns200()
    {
        _factory.PublishStatuses.Setup(r => r.GetByIdAsync((byte)1)).ReturnsAsync(Draft());

        var response = await _client.GetAsync("/api/publishstatuses/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var status = await response.Content.ReadFromJsonAsync<PublishStatus>();
        Assert.Equal("草稿", status!.Description);
    }

    [Fact]
    public async Task GetPublishStatusById_Missing_Returns404()
    {
        _factory.PublishStatuses.Setup(r => r.GetByIdAsync((byte)99)).ReturnsAsync((PublishStatus?)null);

        var response = await _client.GetAsync("/api/publishstatuses/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostPublishStatuses_Valid_Returns201WithLocationHeader()
    {
        _factory.PublishStatuses.Setup(r => r.ExistsAsync((byte)3)).ReturnsAsync(false);
        _factory.PublishStatuses
            .Setup(r => r.CreateAsync(It.IsAny<PublishStatusRequest>()))
            .ReturnsAsync(new PublishStatus { Pkid = 3, Description = "已停用", IsDiscontinued = true });

        var response = await _client.PostAsJsonAsync("/api/publishstatuses", new PublishStatusRequest
        {
            Pkid = 3,
            Description = "已停用",
            IsDiscontinued = true
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/publishstatuses/3", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<PublishStatus>();
        Assert.Equal(3, created!.Pkid);
    }

    [Fact]
    public async Task PostPublishStatuses_DuplicatePkid_Returns409()
    {
        _factory.PublishStatuses.Setup(r => r.ExistsAsync((byte)1)).ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync("/api/publishstatuses", new PublishStatusRequest
        {
            Pkid = 1,
            Description = "草稿"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        _factory.PublishStatuses.Verify(r => r.CreateAsync(It.IsAny<PublishStatusRequest>()), Times.Never);
    }

    [Fact]
    public async Task PostPublishStatuses_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/publishstatuses", new { description = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutPublishStatuses_TakesPkidFromBody_Returns200()
    {
        PublishStatusRequest? received = null;
        _factory.PublishStatuses
            .Setup(r => r.UpdateAsync(It.IsAny<PublishStatusRequest>()))
            .Callback<PublishStatusRequest>(req => received = req)
            .ReturnsAsync(new PublishStatus { Pkid = 1, Description = "草稿（修改）", IsDraft = true });

        var response = await _client.PutAsJsonAsync("/api/publishstatuses", new PublishStatusRequest
        {
            Pkid = 1,
            Description = "草稿（修改）",
            IsDraft = true
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<PublishStatus>();
        Assert.Equal("草稿（修改）", updated!.Description);

        Assert.NotNull(received);
        Assert.Equal(1, received!.Pkid);
    }

    [Fact]
    public async Task PutPublishStatuses_MissingStatus_Returns404()
    {
        _factory.PublishStatuses
            .Setup(r => r.UpdateAsync(It.IsAny<PublishStatusRequest>()))
            .ReturnsAsync((PublishStatus?)null);

        var response = await _client.PutAsJsonAsync("/api/publishstatuses", new PublishStatusRequest
        {
            Pkid = 99,
            Description = "Ghost"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeletePublishStatus_WithDependents_Returns409()
    {
        _factory.PublishStatuses.Setup(r => r.GetDependentCountAsync((byte)1)).ReturnsAsync(5);

        var response = await _client.DeleteAsync("/api/publishstatuses/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeletePublishStatus_Unused_Returns204()
    {
        _factory.PublishStatuses.Setup(r => r.GetDependentCountAsync((byte)3)).ReturnsAsync(0);
        _factory.PublishStatuses.Setup(r => r.DeleteAsync((byte)3)).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/publishstatuses/3");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupPublishStatuses_Returns200WithStatuses()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetPublishStatusesAsync()).ReturnsAsync([
            new PublishStatusLookup { Pkid = 1, Description = "草稿" }
        ]);

        var response = await _client.GetAsync("/api/lookups/publish-statuses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var statuses = await response.Content.ReadFromJsonAsync<List<PublishStatusLookup>>();
        Assert.Single(statuses!);
        Assert.Equal("草稿", statuses![0].Description);
    }
}
