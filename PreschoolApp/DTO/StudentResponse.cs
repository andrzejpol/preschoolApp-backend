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
    List<int> GroupIds)
{
    public static StudentResponse From(Student student) => new(
        student.StudentId,
        student.FirstName,
        student.LastName,
        DateOnly.FromDateTime(student.DateOfBirth),
        student.Age,
        PersonResponse.From(student.Parent),
        student.Status.ToString(),
        student.StudentGroups?.Select(sg => sg.GroupId).ToList() ?? []);
}
