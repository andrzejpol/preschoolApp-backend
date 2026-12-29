using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Models;

public class Announcement : BaseEntity
{
    public int AuthorId { get; set; }
    public User Author { get; set; }

    // Null means the whole preschool.
    public int? GroupId { get; set; }
    public Group? Group { get; set; }

    [MaxLength(100)]
    public string Title { get; set; }

    [MaxLength(2000)]
    public string Content { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
