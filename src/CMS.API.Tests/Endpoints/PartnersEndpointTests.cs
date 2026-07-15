using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the Partner HTTP surface: routes, verbs, payloads, status codes.</summary>
public class PartnersEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public PartnersEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.Partners.Reset();
        _client = factory.CreateClient();
    }

    private static Partner Acme() => new()
    {
        Pkid = 1,
        Name = "Acme",
        AppKey = "ACME",
        NameOnPartnerMenu = "Acme 合作夥伴",
        NameOnCourseDetailPage = "Acme",
        DisplayOrder = 1,
        ImageFilename = "acme.png"
    };

    [Fact]
    public async Task GetPartners_Returns200WithList()
    {
        _factory.Partners.Setup(r => r.GetAllAsync()).ReturnsAsync([Acme()]);

        var response = await _client.GetAsync("/api/partners");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var partners = await response.Content.ReadFromJsonAsync<List<Partner>>();
        Assert.NotNull(partners);
        var partner = Assert.Single(partners);
        Assert.Equal(1, partner.Pkid);
    }

    [Fact]
    public async Task PostPartnersQuery_SendsKeywordFilter_Returns200()
    {
        PartnerQuery? received = null;
        _factory.Partners
            .Setup(r => r.QueryAsync(It.IsAny<PartnerQuery>()))
            .Callback<PartnerQuery>(q => received = q)
            .ReturnsAsync([Acme()]);

        var response = await _client.PostAsJsonAsync(
            "/api/partners/query",
            new PartnerQuery { Keyword = "Acme" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var partners = await response.Content.ReadFromJsonAsync<List<Partner>>();
        Assert.Single(partners!);

        Assert.NotNull(received);
        Assert.Equal("Acme", received!.Keyword);
    }

    [Fact]
    public async Task GetPartnerById_Existing_Returns200()
    {
        _factory.Partners.Setup(r => r.GetByIdAsync((short)1)).ReturnsAsync(Acme());

        var response = await _client.GetAsync("/api/partners/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var partner = await response.Content.ReadFromJsonAsync<Partner>();
        Assert.Equal("Acme", partner!.Name);
    }

    [Fact]
    public async Task GetPartnerById_Missing_Returns404()
    {
        _factory.Partners.Setup(r => r.GetByIdAsync((short)99)).ReturnsAsync((Partner?)null);

        var response = await _client.GetAsync("/api/partners/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostPartners_Valid_Returns201WithLocationHeader_AndServerGeneratedPkid()
    {
        _factory.Partners
            .Setup(r => r.CreateAsync(It.IsAny<PartnerRequest>()))
            .ReturnsAsync(new Partner { Pkid = 2, Name = "Globex", AppKey = "GLBX", NameOnPartnerMenu = "Globex", NameOnCourseDetailPage = "Globex", DisplayOrder = 2 });

        var response = await _client.PostAsJsonAsync("/api/partners", new PartnerRequest
        {
            Name = "Globex",
            AppKey = "GLBX",
            NameOnPartnerMenu = "Globex",
            NameOnCourseDetailPage = "Globex",
            DisplayOrder = 2
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/partners/2", response.Headers.Location!.ToString());
        var created = await response.Content.ReadFromJsonAsync<Partner>();
        Assert.Equal(2, created!.Pkid);
    }

    [Fact]
    public async Task PostPartners_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/partners", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutPartners_TakesPkidFromBody_Returns200()
    {
        PartnerRequest? received = null;
        _factory.Partners
            .Setup(r => r.UpdateAsync(It.IsAny<PartnerRequest>()))
            .Callback<PartnerRequest>(req => received = req)
            .ReturnsAsync(new Partner { Pkid = 1, Name = "Acme（修改）", AppKey = "ACME", NameOnPartnerMenu = "Acme", NameOnCourseDetailPage = "Acme", DisplayOrder = 1 });

        var response = await _client.PutAsJsonAsync("/api/partners", new PartnerRequest
        {
            Pkid = 1,
            Name = "Acme（修改）",
            AppKey = "ACME",
            NameOnPartnerMenu = "Acme",
            NameOnCourseDetailPage = "Acme",
            DisplayOrder = 1
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<Partner>();
        Assert.Equal("Acme（修改）", updated!.Name);

        Assert.NotNull(received);
        Assert.Equal(1, received!.Pkid);
    }

    [Fact]
    public async Task PutPartners_MissingPartner_Returns404()
    {
        _factory.Partners
            .Setup(r => r.UpdateAsync(It.IsAny<PartnerRequest>()))
            .ReturnsAsync((Partner?)null);

        var response = await _client.PutAsJsonAsync("/api/partners", new PartnerRequest
        {
            Pkid = 99,
            Name = "Ghost",
            AppKey = "GH",
            NameOnPartnerMenu = "Ghost",
            NameOnCourseDetailPage = "Ghost"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeletePartner_WithDependents_Returns409()
    {
        _factory.Partners.Setup(r => r.GetDependentCountAsync((short)1)).ReturnsAsync(5);

        var response = await _client.DeleteAsync("/api/partners/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeletePartner_Unused_Returns204()
    {
        _factory.Partners.Setup(r => r.GetDependentCountAsync((short)2)).ReturnsAsync(0);
        _factory.Partners.Setup(r => r.DeleteAsync((short)2)).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/partners/2");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetLookupPartners_Returns200WithPartners()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetPartnersAsync()).ReturnsAsync([
            new PartnerLookup { Pkid = 1, Name = "Acme" }
        ]);

        var response = await _client.GetAsync("/api/lookups/partners");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var partners = await response.Content.ReadFromJsonAsync<List<PartnerLookup>>();
        Assert.Single(partners!);
        Assert.Equal("Acme", partners![0].Name);
    }
}
