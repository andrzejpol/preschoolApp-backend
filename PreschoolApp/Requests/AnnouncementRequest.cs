using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class AnnouncementRequest
{
    // Null means the whole preschool, which only admins can choose.
    public int? GroupId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Content { get; set; }
}
