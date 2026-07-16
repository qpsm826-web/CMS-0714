using CMS.API.Controllers;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CMS.API.Tests.Controllers;

public class FeaturedPromoItemsControllerTests
{
    private readonly Mock<IFeaturedPromoItemRepository> _repository = new(MockBehavior.Strict);
    private readonly FeaturedPromoItemsController _controller;

    public FeaturedPromoItemsControllerTests()
    {
        _controller = new FeaturedPromoItemsController(_repository.Object);
    }

    private static FeaturedPromoItem Slot1() => new()
    {
        Pkid = 1,
        ScheduleOn = new DateOnly(2026, 3, 16),
        TrainingCenterPkid = 1,
        Slot = 1,
        PromotionPkid = 100,
        Topic = "成為能 AI 協作的程式設計師",
        Description = "轉職就業養成班",
        PromoCode = "20251204_SkillTrainAI"
    };

    private static FeaturedPromoItemRequest Slot1Request() => new()
    {
        Pkid = 0,
        ScheduleOn = new DateOnly(2026, 3, 16),
        TrainingCenterPkid = 1,
        Slot = 1,
        PromotionPkid = 100,
        Topic = "成為能 AI 協作的程式設計師",
        Description = "轉職就業養成班"
    };

    // ---------- List ----------

    [Fact]
    public async Task GetAll_ReturnsAllItems()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Slot1()]);

        var result = await _controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var items = Assert.IsAssignableFrom<IEnumerable<FeaturedPromoItem>>(ok.Value).ToList();
        Assert.Single(items);
        Assert.Equal("20251204_SkillTrainAI", items[0].PromoCode);
    }

    // ---------- List (week + training-center filter) ----------

    [Fact]
    public async Task Query_PassesTrainingCenterAndWeekFilter_ToRepository()
    {
        var query = new FeaturedPromoItemQuery
        {
            TrainingCenterPkid = 1,
            ScheduleOnFrom = new DateOnly(2026, 3, 16),
            ScheduleOnTo = new DateOnly(2026, 3, 22)
        };
        _repository.Setup(r => r.QueryAsync(query)).ReturnsAsync([Slot1()]);

        var result = await _controller.Query(query);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Single(Assert.IsAssignableFrom<IEnumerable<FeaturedPromoItem>>(ok.Value));
        _repository.Verify(r => r.QueryAsync(query), Times.Once);
    }

    [Fact]
    public async Task Query_WithNullBody_FallsBackToEmptyQuery()
    {
        _repository.Setup(r => r.QueryAsync(It.IsAny<FeaturedPromoItemQuery>())).ReturnsAsync([Slot1()]);

        var result = await _controller.Query(null!);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Single(Assert.IsAssignableFrom<IEnumerable<FeaturedPromoItem>>(ok.Value));
    }

    // ---------- View ----------

    [Fact]
    public async Task GetById_Existing_ReturnsItem()
    {
        _repository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(Slot1());

        var result = await _controller.GetById(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(1, Assert.IsType<FeaturedPromoItem>(ok.Value).Pkid);
    }

    [Fact]
    public async Task GetById_Missing_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((FeaturedPromoItem?)null);

        var result = await _controller.GetById(99);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    // ---------- Create ----------

    [Fact]
    public async Task Create_EmptySlot_Returns201WithServerGeneratedPkid()
    {
        var request = Slot1Request();
        _repository.Setup(r => r.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 0)).ReturnsAsync(false);
        _repository.Setup(r => r.CreateAsync(request)).ReturnsAsync(Slot1());

        var result = await _controller.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(FeaturedPromoItemsController.GetById), createdAt.ActionName);
        Assert.Equal(1, createdAt.RouteValues!["id"]);
        _repository.Verify(r => r.CreateAsync(request), Times.Once);
    }

    [Fact]
    public async Task Create_OccupiedSlot_Returns409_AndDoesNotInsert()
    {
        var request = Slot1Request();
        _repository.Setup(r => r.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 0)).ReturnsAsync(true);

        var result = await _controller.Create(request);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal("Slot occupied", Assert.IsType<ProblemDetails>(conflict.Value).Title);
        _repository.Verify(r => r.CreateAsync(It.IsAny<FeaturedPromoItemRequest>()), Times.Never);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_TakesPkidFromBody_ReturnsUpdatedItem()
    {
        var request = Slot1Request();
        request.Pkid = 1;
        request.Topic = "修改後";
        var updated = Slot1();
        updated.Topic = "修改後";

        _repository.Setup(r => r.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 1)).ReturnsAsync(false);
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync(updated);

        var result = await _controller.Update(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal("修改後", Assert.IsType<FeaturedPromoItem>(ok.Value).Topic);
    }

    [Fact]
    public async Task Update_Missing_ReturnsNotFound()
    {
        var request = Slot1Request();
        request.Pkid = 99;
        _repository.Setup(r => r.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 99)).ReturnsAsync(false);
        _repository.Setup(r => r.UpdateAsync(request)).ReturnsAsync((FeaturedPromoItem?)null);

        var result = await _controller.Update(request);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Update_TargetSlotOccupiedByAnotherRow_Returns409()
    {
        var request = Slot1Request();
        request.Pkid = 1;
        _repository.Setup(r => r.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 1)).ReturnsAsync(true);

        var result = await _controller.Update(request);

        Assert.IsType<ConflictObjectResult>(result.Result);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<FeaturedPromoItemRequest>()), Times.Never);
    }

    // ---------- Move ----------

    [Fact]
    public async Task Move_Existing_Returns204()
    {
        _repository.Setup(r => r.MoveSlotAsync(1, 1)).ReturnsAsync(true);

        var result = await _controller.Move(1, new FeaturedPromoItemMoveRequest { Direction = 1 });

        Assert.IsType<NoContentResult>(result);
        _repository.Verify(r => r.MoveSlotAsync(1, 1), Times.Once);
    }

    [Fact]
    public async Task Move_Missing_Returns404()
    {
        _repository.Setup(r => r.MoveSlotAsync(99, -1)).ReturnsAsync(false);

        var result = await _controller.Move(99, new FeaturedPromoItemMoveRequest { Direction = -1 });

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        _repository.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        var result = await _controller.Delete(1);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        _repository.Setup(r => r.DeleteAsync(99)).ReturnsAsync(false);

        var result = await _controller.Delete(99);

        Assert.IsType<NotFoundResult>(result);
    }
}
