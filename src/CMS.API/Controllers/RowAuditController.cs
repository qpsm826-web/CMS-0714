using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

[ApiController]
[Route("api/rowaudit")]
[Produces("application/json")]
public class RowAuditController : ControllerBase
{
    private readonly IRowAuditRepository _repository;

    public RowAuditController(IRowAuditRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// The Row Audit history of a single record — every change to one row of <paramref name="tableName"/>
    /// with the given <paramref name="pkid"/>, newest first (e.g. <c>?tableName=Course&amp;pkid=123</c>).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<RowAuditEntry>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<RowAuditEntry>>> Get([FromQuery] string? tableName, [FromQuery] int pkid)
    {
        if (string.IsNullOrWhiteSpace(tableName))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Missing tableName",
                Detail = "tableName 為必填。"
            });
        }

        // PrimaryKeyValues is stored as the pkid's string form.
        var entries = await _repository.GetForRecordAsync(tableName, pkid.ToString());
        return Ok(entries);
    }
}
