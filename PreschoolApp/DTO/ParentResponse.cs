using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record ChildResponse(int Id, string FirstName, string LastName, int Age, string Status)
{
    public static ChildResponse From(Student student) =>
        new(student.StudentId, student.FirstName, student.LastName, student.Age, student.Status.ToString());
}

public record ParentResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<ChildResponse> Children);
