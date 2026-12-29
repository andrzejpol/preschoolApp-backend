using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Models;

// One person can be an emergency contact, be allowed to pick the child up, or both.
public class CardPerson : BaseEntity
{
    public int ChildId { get; set; }

    // Says whom to call first.
    public int Position { get; set; }

    [MaxLength(100)]
    public string FullName { get; set; }

    [MaxLength(50)]
    public string Relation { get; set; }

    [MaxLength(30)]
    public string Phone { get; set; }

    public bool IsEmergencyContact { get; set; }
    public bool CanPickUp { get; set; }
}
