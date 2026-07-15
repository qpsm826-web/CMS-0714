using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Write DTO for dbo.CourseGroup. Pkid is IDENTITY — ignored on create (server-generated via
/// SCOPE_IDENTITY()), present only so PUT can carry it in the body.</summary>
public class CourseGroupRequest
{
    public short Pkid { get; set; }

    [Required]
    [StringLength(100)]
    public string Description { get; set; } = string.Empty;
}
