using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class AttendanceRequest
{
    [Required]
    public int? ChildId { get; set; }

    [Required]
    public bool? IsPresent { get; set; }
}
