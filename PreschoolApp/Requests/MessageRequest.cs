using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class MessageRequest
{
    [Required]
    [MaxLength(2000)]
    public string Content { get; set; }
}
