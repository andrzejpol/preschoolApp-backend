using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class UpdateReviewRequest
{
    [Required]
    [MaxLength(500)]
    public string Content { get; set; }
}
