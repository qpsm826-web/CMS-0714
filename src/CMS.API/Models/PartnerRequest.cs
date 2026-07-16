using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Write DTO for dbo.Partner. Pkid is IDENTITY — ignored on create (server-generated via
/// SCOPE_IDENTITY()), present only so PUT can carry it in the body.</summary>
public class PartnerRequest
{
    public short Pkid { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string AppKey { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string NameOnPartnerMenu { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string NameOnCourseDetailPage { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    [StringLength(50)]
    public string? ImageFilename { get; set; }
}
