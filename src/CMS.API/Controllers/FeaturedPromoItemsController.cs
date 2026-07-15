using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

[ApiController]
[Route("api/featuredpromoitems")]
[Produces("application/json")]
public class FeaturedPromoItemsController : ControllerBase
{
    private readonly IFeaturedPromoItemRepository _repository;

    public FeaturedPromoItemsController(IFeaturedPromoItemRepository repository)
    {
        _repository = repository;
    }

    /// <summary>All featured promo items.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FeaturedPromoItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FeaturedPromoItem>>> GetAll()
    {
        var items = await _repository.GetAllAsync();
        return Ok(items);
    }

    /// <summary>Filtered search — one training center (tab) and one Monday–Sunday week.</summary>
    [HttpPost("query")]
    [ProducesResponseType(typeof(IEnumerable<FeaturedPromoItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FeaturedPromoItem>>> Query([FromBody] FeaturedPromoItemQuery query)
    {
        var items = await _repository.QueryAsync(query ?? new FeaturedPromoItemQuery());
        return Ok(items);
    }

    /// <summary>Single item by pkid.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FeaturedPromoItem), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeaturedPromoItem>> GetById(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Create an item. Pkid is IDENTITY — any value in the body is ignored. 409 when the
    /// (ScheduleOn, TrainingCenter, Slot) cell is already occupied.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(FeaturedPromoItem), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FeaturedPromoItem>> Create([FromBody] FeaturedPromoItemRequest request)
    {
        if (await _repository.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, 0))
        {
            return SlotConflict(request.Slot);
        }

        var created = await _repository.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Pkid }, created);
    }

    /// <summary>Update an item. The pkid comes from the body, not the route. 409 when the target
    /// cell is occupied by a different row.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(FeaturedPromoItem), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FeaturedPromoItem>> Update([FromBody] FeaturedPromoItemRequest request)
    {
        if (await _repository.SlotTakenAsync(request.ScheduleOn, request.TrainingCenterPkid, request.Slot, request.Pkid))
        {
            return SlotConflict(request.Slot);
        }

        var updated = await _repository.UpdateAsync(request);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Move an item up/down a slot (+1 / -1), swapping with the adjacent slot's occupant.</summary>
    [HttpPost("{id:int}/move")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Move(int id, [FromBody] FeaturedPromoItemMoveRequest request)
    {
        var moved = await _repository.MoveSlotAsync(id, request?.Direction ?? 0);
        return moved ? NoContent() : NotFound();
    }

    /// <summary>Delete an item. Nothing references FeaturedPromoItem, so there are no dependents.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _repository.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    private ConflictObjectResult SlotConflict(byte slot) => Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Slot occupied",
        Detail = $"此日期／訓練中心的第 {slot} 位已有上稿資料，無法重複。"
    });
}
