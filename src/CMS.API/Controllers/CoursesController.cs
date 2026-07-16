using System.Diagnostics;
using CMS.API.Documents;
using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

[ApiController]
[Route("api/courses")]
[Produces("application/json")]
public class CoursesController : ControllerBase
{
    private readonly ICourseRepository _repository;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(ICourseRepository repository, ILogger<CoursesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>All courses.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Course>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Course>>> GetAll()
    {
        var courses = await _repository.GetAllAsync();
        return Ok(courses);
    }

    /// <summary>Filtered search.</summary>
    [HttpPost("query")]
    [ProducesResponseType(typeof(IEnumerable<Course>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Course>>> Query([FromBody] CourseQuery query)
    {
        var courses = await _repository.QueryAsync(query ?? new CourseQuery());
        return Ok(courses);
    }

    /// <summary>Single course by pkid (includes n-n Certification/JobCategory lists).</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Course), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Course>> GetById(int id)
    {
        var course = await _repository.GetByIdAsync(id);
        return course is null ? NotFound() : Ok(course);
    }

    /// <summary>Renders the partner-facing course sheet (課程簡介) as a PDF; 404 when the
    /// course doesn't exist. The filename is also constructed client-side in
    /// course-detail.ts — keep the two formats in sync.</summary>
    [HttpGet("{id}/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPdf(int id)
    {
        var course = await _repository.GetByIdAsync(id);
        if (course is null)
        {
            return NotFound();
        }

        var stopwatch = Stopwatch.StartNew();
        var bytes = CoursePdfDocument.Render(course);
        stopwatch.Stop();

        // Adoption instrument: this log line is how "hand-made sheets stopped" gets measured.
        _logger.LogInformation(
            "Course PDF exported: courseId={CourseId} pkid={Pkid} user={User} bytes={Bytes} durationMs={DurationMs}",
            course.CourseId, course.Pkid, User?.Identity?.Name ?? "(unknown)", bytes.Length,
            stopwatch.ElapsedMilliseconds);

        var fileName = $"課程簡介-{course.CourseId}-{CoursePdfDocument.TaipeiToday():yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    /// <summary>Create a course. Pkid is IDENTITY — any value in the body is ignored.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(Course), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Course>> Create([FromBody] CourseRequest request)
    {
        var created = await _repository.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Pkid }, created);
    }

    /// <summary>Update a course. The pkid comes from the body, not the route.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(Course), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Course>> Update([FromBody] CourseRequest request)
    {
        var updated = await _repository.UpdateAsync(request);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a course. Blocked while CourseFAQ, CourseRelatedLink or HotCourse rows still
    /// reference it.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var dependentCount = await _repository.GetDependentCountAsync(id);
        if (dependentCount > 0)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Course in use",
                Detail = $"此課程仍有 {dependentCount} 筆資料使用中，無法刪除。"
            });
        }

        var deleted = await _repository.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
