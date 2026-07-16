using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

// Publish-status management is an Admin-only area. Enforced server-side by role (non-Admin → 403);
// the frontend menu gate is UX only. The publish-status options non-Admin course editing needs
// come from LookupsController (/api/lookups/publish-statuses), not this CRUD controller.
[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/publishstatuses")]
[Produces("application/json")]
public class PublishStatusesController : ControllerBase
{
    private readonly IPublishStatusRepository _repository;

    public PublishStatusesController(IPublishStatusRepository repository)
    {
        _repository = repository;
    }

    /// <summary>All publish statuses.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PublishStatus>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PublishStatus>>> GetAll()
    {
        var statuses = await _repository.GetAllAsync();
        return Ok(statuses);
    }

    /// <summary>Filtered search.</summary>
    [HttpPost("query")]
    [ProducesResponseType(typeof(IEnumerable<PublishStatus>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PublishStatus>>> Query([FromBody] PublishStatusQuery query)
    {
        var statuses = await _repository.QueryAsync(query ?? new PublishStatusQuery());
        return Ok(statuses);
    }

    /// <summary>Single publish status by pkid.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PublishStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublishStatus>> GetById(byte id)
    {
        var status = await _repository.GetByIdAsync(id);
        return status is null ? NotFound() : Ok(status);
    }

    /// <summary>Create a publish status. Pkid is not server-generated — it comes from the body.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PublishStatus), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublishStatus>> Create([FromBody] PublishStatusRequest request)
    {
        if (await _repository.ExistsAsync(request.Pkid))
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplicate Pkid",
                Detail = $"發布狀態代碼 '{request.Pkid}' 已存在。"
            });
        }

        var created = await _repository.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Pkid }, created);
    }

    /// <summary>Update a publish status. The pkid comes from the body, not the route.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(PublishStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublishStatus>> Update([FromBody] PublishStatusRequest request)
    {
        var updated = await _repository.UpdateAsync(request);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a publish status. Blocked while Course or Promotion2 rows still reference it.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(byte id)
    {
        var dependentCount = await _repository.GetDependentCountAsync(id);
        if (dependentCount > 0)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "PublishStatus in use",
                Detail = $"此發布狀態仍有 {dependentCount} 筆資料使用中，無法刪除。"
            });
        }

        var deleted = await _repository.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
