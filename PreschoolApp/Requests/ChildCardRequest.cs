using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Requests;

public class CardPersonRequest : IValidatableObject
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; }

    [Required]
    [MaxLength(50)]
    public string Relation { get; set; }

    [Required]
    [MaxLength(30)]
    [RegularExpression(@"\+?([ ()-]*[0-9]){7,15}", ErrorMessage = "Enter a valid phone number.")]
    public string Phone { get; set; }

    public bool IsEmergencyContact { get; set; }
    public bool CanPickUp { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsEmergencyContact && !CanPickUp)
        {
            yield return new ValidationResult("Choose what this person is for.", [nameof(IsEmergencyContact)]);
        }
    }
}

public class ChildCardRequest : IValidatableObject
{
    [MaxLength(500)]
    public string? Allergies { get; set; }

    // Stated separately, so that a forgotten field is never read as "no allergies".
    public bool HasNoAllergies { get; set; }

    [MaxLength(1000)]
    public string? HealthNotes { get; set; }

    [Required]
    [MaxLength(10)]
    public List<CardPersonRequest> People { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Allergies) != HasNoAllergies)
        {
            yield return new ValidationResult(
                "Either describe the allergies or confirm that there are none.", [nameof(Allergies)]);
        }

        if (!People.Any(p => p is { IsEmergencyContact: true }) || People.Contains(null!))
        {
            yield return new ValidationResult("Add at least one emergency contact.", [nameof(People)]);
        }
    }
}
