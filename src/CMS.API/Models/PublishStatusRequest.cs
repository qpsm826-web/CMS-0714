using System.ComponentModel.DataAnnotations;

namespace CMS.API.Models;

/// <summary>Write DTO for dbo.PublishStatus. Pkid is not IDENTITY — the client supplies it on
/// create, and it is immutable afterwards.</summary>
public class PublishStatusRequest
{
    [Required]
    public byte Pkid { get; set; }

    [Required]
    [StringLength(50)]
    public string Description { get; set; } = string.Empty;

    public bool IsDraft { get; set; }
    public bool IsPublished { get; set; }
    public bool IsDiscontinued { get; set; }
}
