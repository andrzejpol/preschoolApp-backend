using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

// A range of days, both ends included.
public class AbsenceRequest : IValidatableObject
{
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From < DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Past days cannot be changed.", [nameof(From)]);
        }

        if (To < From)
        {
            yield return new ValidationResult("The last day cannot be before the first one.", [nameof(To)]);
        }
    }
}
