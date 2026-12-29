using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Models;

// Health and contact details, filled in by the parent. There is no card until the first save.
public class ChildCard
{
    [Key]
    public int ChildId { get; set; }
    public Student Child { get; set; }

    // Empty means that the parent confirmed there are no allergies.
    [MaxLength(500)]
    public string Allergies { get; set; }

    [MaxLength(1000)]
    public string HealthNotes { get; set; }

    public DateTime UpdatedAt { get; set; }
    public List<CardPerson> People { get; set; } = [];
}
