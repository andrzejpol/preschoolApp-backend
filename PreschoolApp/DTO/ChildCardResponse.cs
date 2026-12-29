using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record CardPersonResponse(
    string FullName, string Relation, string Phone, bool IsEmergencyContact, bool CanPickUp);

// Until the parent fills in the card, UpdatedAt and Allergies are null.
// Empty Allergies mean that the parent confirmed there are none.
public record ChildCardResponse(
    DateTime? UpdatedAt, string? Allergies, string HealthNotes, IReadOnlyList<CardPersonResponse> People)
{
    public static ChildCardResponse From(ChildCard? card) => card == null
        ? new ChildCardResponse(null, null, "", [])
        : new ChildCardResponse(card.UpdatedAt, card.Allergies, card.HealthNotes, card.People
            .OrderBy(p => p.Position)
            .Select(p => new CardPersonResponse(p.FullName, p.Relation, p.Phone, p.IsEmergencyContact, p.CanPickUp))
            .ToList());
}
