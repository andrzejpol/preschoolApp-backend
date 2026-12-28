using System.ComponentModel.DataAnnotations;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

// What a parent fills in; the parent is taken from the token.
public class ChildRequest : IValidatableObject
{
    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; }

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; }

    [Required]
    public DateOnly? DateOfBirth { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Date of birth must be in the past.", [nameof(DateOfBirth)]);
        }
    }

    public Student ToStudent(int parentId, Student.EnrollmentStatus status) => new()
    {
        FirstName = FirstName,
        LastName = LastName,
        DateOfBirth = DateOfBirth!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
        ParentId = parentId,
        Status = status
    };
}
