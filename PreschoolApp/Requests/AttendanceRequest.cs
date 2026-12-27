using System.ComponentModel.DataAnnotations;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

public class AttendanceRequest
{
    // Leave out to add a new entry.
    public int AttendanceId { get; set; }

    [Required]
    public int? ChildId { get; set; }

    [Required]
    public DateOnly? AttendanceDate { get; set; }

    [Required]
    public bool? IsPresent { get; set; }

    public Attendance ToAttendance() => new()
    {
        AttendanceId = AttendanceId,
        ChildId = ChildId!.Value,
        AttendanceDate = AttendanceDate!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
        IsPresent = IsPresent!.Value
    };
}
