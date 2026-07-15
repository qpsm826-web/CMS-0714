using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class PartnersControllerTests
{
    private readonly Mock<IPartnerRepository> _repository = new(MockBehavior.Strict);
    private readonly PartnersController _controller;

    public PartnersControllerTests()
    {
        _controller = new PartnersController(_repository.Object);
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

    private static Partner Globex() => new()
    {
        Pkid = 2,
        Name = "Globex",
        AppKey = "GLBX",
        NameOnPartnerMenu = "Globex 合作夥伴",
        NameOnCourseDetailPage = "Globex",
        DisplayOrder = 2,
        ImageFilename = null
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllPartners()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Acme(), Globex()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var partners = Assert.IsAssignableFrom<IEnumerable<Partner>>(ok.Value).ToList();
        Assert.Equal(2, partners.Count);
        Assert.Equal(1, partners[0].Pkid);
    }

    // ---------- List (query filter) ----------

    [Fact]
    public async Task Query_PassesFilterToRepository_AndReturnsMatches()
    {
        var query = new PartnerQuery { Keyword = "Acme" };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Acme()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var partners = Assert.IsAssignableFrom<IEnumerable<Partner>>(ok.Value).ToList();
        Assert.Single(partners);
        Assert.Equal("Acme", partners[0].Name);
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<PartnerQuery>())).ReturnsAsync([Acme(), Globex()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(2, Assert.IsAssignableFrom<IEnumerable<Partner>>(ok.Value).Count());
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_ExistingPartner_ReturnsPartner()
    {
        _repository.Setup(r => r.GetByIdAsync((short)1)).ReturnsAsync(Acme());

        var result = await _controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var partner = Assert.IsType<Partner>(ok.Value);
        Assert.Equal("Acme", partner.Name);
    }

    [Fact]
    public async Task GetById_MissingPartner_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync((short)99)).ReturnsAsync((Partner?)null);

        var result = await _controller.GetById(99);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Add ----------

    [Fact]
    public async Task Create_NewPartner_Returns201WithLocation_AndServerGeneratedPkid()
    {
        var request = new PartnerRequest
        {
            Pkid = 0,
            Name = "Globex",
            AppKey = "GLBX",
            NameOnPartnerMenu = "Globex 合作夥伴",
            NameOnCourseDetailPage = "Globex",
            DisplayOrder = 2
        };
        var created = Globex();

        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(created);

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(PartnersController.GetById), createdAt.ActionName);
        Assert.Equal((short)2, createdAt.RouteValues!["id"]);
        Assert.Same(created, createdAt.Value);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    // ---------- Edit ----------

    [Fact]
    public async Task Update_ExistingPartner_ReturnsUpdatedPartner()
    {
        var request = new PartnerRequest { Pkid = 1, Name = "Acme（修改）", AppKey = "ACME", NameOnPartnerMenu = "Acme", NameOnCourseDetailPage = "Acme", DisplayOrder = 1 };
        var updated = new Partner { Pkid = 1, Name = "Acme（修改）", AppKey = "ACME", NameOnPartnerMenu = "Acme", NameOnCourseDetailPage = "Acme", DisplayOrder = 1 };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var partner = Assert.IsType<Partner>(ok.Value);
        Assert.Equal("Acme（修改）", partner.Name);
    }

    [Fact]
    public async Task Update_MissingPartner_ReturnsNotFound()
    {
        var request = new PartnerRequest { Pkid = 99, Name = "Ghost", AppKey = "GH", NameOnPartnerMenu = "Ghost", NameOnCourseDetailPage = "Ghost" };
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((Partner?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UnusedPartner_Returns204()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)2)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((short)2)).ReturnsAsync(true);

        var result = await _controller.Delete(2);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_PartnerWithDependents_Returns409()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)1)).ReturnsAsync(5);

        var result = await _controller.Delete(1);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Partner in use", problem.Title);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<short>()), Times.Never);
    }

    [Fact]
    public async Task Delete_MissingPartner_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetDependentCountAsync((short)99)).ReturnsAsync(0);
        _repository.Setup(r => r.DeleteAsync((short)99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
