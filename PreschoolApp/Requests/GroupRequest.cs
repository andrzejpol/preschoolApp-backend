using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class GroupRequest
{
    [Required]
    public string GroupName { get; set; }
}
