using CMS.API.Models;
using CMS.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace CMS.API.Controllers;

[ApiController]
[Route("api/lookups")]
[Produces("application/json")]
public class LookupsController : ControllerBase
{
    private readonly ILookupRepository _repository;

    public LookupsController(ILookupRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Slim AppUser list for FK / n-n pickers.</summary>
    [HttpGet("appusers")]
    [ProducesResponseType(typeof(IEnumerable<AppUserLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppUserLookup>>> GetAppUsers()
    {
        var users = await _repository.GetAppUsersAsync();
        return Ok(users);
    }

    /// <summary>Slim AppRole list for the AppUser role multiselect.</summary>
    [HttpGet("approles")]
    [ProducesResponseType(typeof(IEnumerable<AppRoleLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppRoleLookup>>> GetAppRoles()
    {
        var roles = await _repository.GetAppRolesAsync();
        return Ok(roles);
    }

    /// <summary>Slim PublishStatus list for future FK pickers (Course, Promotion2).</summary>
    [HttpGet("publish-statuses")]
    [ProducesResponseType(typeof(IEnumerable<PublishStatusLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PublishStatusLookup>>> GetPublishStatuses()
    {
        var statuses = await _repository.GetPublishStatusesAsync();
        return Ok(statuses);
    }

    /// <summary>Slim Partner list for future FK pickers (Certification, Course, PartnerCourseGroup).</summary>
    [HttpGet("partners")]
    [ProducesResponseType(typeof(IEnumerable<PartnerLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PartnerLookup>>> GetPartners()
    {
        var partners = await _repository.GetPartnersAsync();
        return Ok(partners);
    }

    /// <summary>Slim CourseGroup list for future FK pickers (Course, PartnerCourseGroup).</summary>
    [HttpGet("course-groups")]
    [ProducesResponseType(typeof(IEnumerable<CourseGroupLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CourseGroupLookup>>> GetCourseGroups()
    {
        var courseGroups = await _repository.GetCourseGroupsAsync();
        return Ok(courseGroups);
    }

    /// <summary>Slim Certification list for the Course N-N multiselect.</summary>
    [HttpGet("certifications")]
    [ProducesResponseType(typeof(IEnumerable<CertificationLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CertificationLookup>>> GetCertifications()
    {
        var certifications = await _repository.GetCertificationsAsync();
        return Ok(certifications);
    }

    /// <summary>Slim JobCategory list for the Course N-N multiselect.</summary>
    [HttpGet("job-categories")]
    [ProducesResponseType(typeof(IEnumerable<JobCategoryLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<JobCategoryLookup>>> GetJobCategories()
    {
        var jobCategories = await _repository.GetJobCategoriesAsync();
        return Ok(jobCategories);
    }

    /// <summary>Slim Course list for future FK pickers (CourseFAQ, CourseRelatedLink, HotCourse).</summary>
    [HttpGet("courses")]
    [ProducesResponseType(typeof(IEnumerable<CourseLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CourseLookup>>> GetCourses()
    {
        var courses = await _repository.GetCoursesAsync();
        return Ok(courses);
    }

    /// <summary>Slim TrainingCenter list — powers the FeaturedPromoItem board's training-center tabs.</summary>
    [HttpGet("training-centers")]
    [ProducesResponseType(typeof(IEnumerable<TrainingCenterLookup>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TrainingCenterLookup>>> GetTrainingCenters()
    {
        var trainingCenters = await _repository.GetTrainingCentersAsync();
        return Ok(trainingCenters);
    }

    /// <summary>Resolve a PromoCode to its Promotion2 row — used by the promo board to set
    /// Promotion_pkid from a typed code. 404 when the code is unknown.</summary>
    [HttpGet("promotions/{promoCode}")]
    [ProducesResponseType(typeof(PromotionLookup), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PromotionLookup>> GetPromotionByCode(string promoCode)
    {
        var promotion = await _repository.GetPromotionByCodeAsync(promoCode);
        return promotion is null ? NotFound() : Ok(promotion);
    }
}
