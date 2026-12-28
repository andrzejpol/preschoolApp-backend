using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record StudentResponse(
    int StudentId,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    int Age,
    PersonResponse Parent,
    string Status,
    List<GroupNameResponse> Groups)
{
    public static StudentResponse From(Student student) => new(
        student.StudentId,
        student.FirstName,
        student.LastName,
        DateOnly.FromDateTime(student.DateOfBirth),
        student.Age,
        PersonResponse.From(student.Parent),
        student.Status.ToString(),
        student.StudentGroups?
            .Select(sg => new GroupNameResponse(sg.GroupId, sg.Group.Name))
            .OrderBy(g => g.Name)
            .ToList() ?? []);
}
