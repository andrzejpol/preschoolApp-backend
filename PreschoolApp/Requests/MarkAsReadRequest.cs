using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class MarkAsReadRequest
{
    [Required]
    public int? LastMessageId { get; set; }
}
