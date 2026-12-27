using System.ComponentModel.DataAnnotations;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

public class EventRequest
{
    [Required]
    public string Title { get; set; }

    public string? Description { get; set; }

    [Required]
    public string Group { get; set; }

    [Required]
    public DateOnly? EventDate { get; set; }

    [Required]
    public TimeSpan? StartTime { get; set; }

    [Required]
    public TimeSpan? EndTime { get; set; }

    public Event ToEvent(int createdBy) => new()
    {
        Title = Title,
        Description = Description ?? "",
        Group = Group,
        EventDate = EventDate!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
        StartTime = StartTime!.Value,
        EndTime = EndTime!.Value,
        CreatedBy = createdBy
    };
}
