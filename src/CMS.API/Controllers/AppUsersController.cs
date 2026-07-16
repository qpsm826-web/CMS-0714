using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

// User management is an Admin-only area (mirrors the 系統管理 Admin menu). Enforced server-side by
// role — a non-Admin token gets 403 — because the frontend menu gate is UX only. Lookups that
// non-Admin features need (e.g. the AppUser multiselect) come from LookupsController, not here.
[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/appusers")]
[Produces("application/json")]
public class AppUsersController : ControllerBase
{
    private readonly IAppUserRepository _repository;

    public AppUsersController(IAppUserRepository repository)
    {
        _repository = repository;
    }

    /// <summary>All users.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AppUser>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppUser>>> GetAll()
    {
        var users = await _repository.GetAllAsync();
        return Ok(users);
    }

    /// <summary>Filtered search.</summary>
    [HttpPost("query")]
    [ProducesResponseType(typeof(IEnumerable<AppUser>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppUser>>> Query([FromBody] AppUserQuery query)
    {
        var users = await _repository.QueryAsync(query ?? new AppUserQuery());
        return Ok(users);
    }

    /// <summary>Single user by UserId (string PK).</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AppUser), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppUser>> GetById(string id)
    {
        var user = await _repository.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(user);
    }

    /// <summary>Create a user. The initial password is the system default (hashed server-side).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AppUser), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppUser>> Create([FromBody] AppUserRequest request)
    {
        if (await _repository.ExistsAsync(request.UserId))
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplicate UserId",
                Detail = $"使用者帳號 '{request.UserId}' 已存在。"
            });
        }

        var created = await _repository.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.UserId }, created);
    }

    /// <summary>Update a user. The UserId comes from the body; PasswordHash is left untouched.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(AppUser), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppUser>> Update([FromBody] AppUserRequest request)
    {
        var updated = await _repository.UpdateAsync(request);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a user (its role assignments are removed with it).</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await _repository.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Reset the user's password back to the system default. Admin-only: the role is enforced
    /// server-side via the "Admin" role claim, so a non-Admin caller gets 403 even with a valid
    /// token. No password or hash crosses the wire — only the target UserId in, success/failure out.
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("{id}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var reset = await _repository.ResetPasswordAsync(id);
        return reset ? NoContent() : NotFound();
    }
}
