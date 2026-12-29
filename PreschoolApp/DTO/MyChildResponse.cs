using PreschoolApp.Models;

namespace PreschoolApp.DTO;

// What a parent sees about their own child. Absences are the reported days from today on.
public record MyChildResponse(
    int Id, string FirstName, string LastName, int Age, string Status, IReadOnlyList<DateOnly> Absences,
    bool HasCard)
{
    public static MyChildResponse From(Student child, IEnumerable<DateOnly> absences, bool hasCard) => new(
        child.StudentId, child.FirstName, child.LastName, child.Age, child.Status.ToString(), absences.Order().ToList(),
        hasCard);
}
