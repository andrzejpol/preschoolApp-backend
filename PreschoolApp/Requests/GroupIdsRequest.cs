using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class GroupIdsRequest
{
    // The full list: groups left out are taken away from the person.
    [Required]
    public List<int>? GroupIds { get; set; }
}
