using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class TeacherGroupsRequest
{
    // The full list: groups left out are taken away from the teacher.
    [Required]
    public List<int>? GroupIds { get; set; }
}
