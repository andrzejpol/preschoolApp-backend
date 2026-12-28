using System.ComponentModel.DataAnnotations;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

public class StudentRequest : ChildRequest
{
    [Required]
    public int? ParentId { get; set; }

    // A child added by an admin needs no approval.
    public Student ToStudent() => ToStudent(ParentId!.Value, Student.EnrollmentStatus.Approved);
}
