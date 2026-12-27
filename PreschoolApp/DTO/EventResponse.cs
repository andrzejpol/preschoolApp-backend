using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record EventResponse(
    int EventId,
    string Title,
    string Description,
    string Group,
    DateOnly EventDate,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int CreatedBy)
{
    public static EventResponse From(Event item) => new(
        item.EventId,
        item.Title,
        item.Description,
        item.Group,
        DateOnly.FromDateTime(item.EventDate),
        item.StartTime,
        item.EndTime,
        item.CreatedBy);
}
