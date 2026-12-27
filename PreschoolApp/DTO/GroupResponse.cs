using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record GroupResponse(int Id, string Name, DateTime CreatedAt, string Supervisor)
{
    public static GroupResponse From(Group group) => new(
        group.Id,
        group.Name,
        group.CreatedAt,
        string.Join(", ", group.TeacherGroups.Select(tg => $"{tg.Teacher.FirstName} {tg.Teacher.LastName}")));
}
