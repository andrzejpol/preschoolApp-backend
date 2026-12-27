using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record AttendanceResponse(
    int AttendanceId,
    int ChildId,
    string FirstName,
    string LastName,
    DateOnly AttendanceDate,
    bool IsPresent)
{
    public static AttendanceResponse From(Attendance attendance) => new(
        attendance.AttendanceId,
        attendance.ChildId,
        attendance.Student.FirstName,
        attendance.Student.LastName,
        DateOnly.FromDateTime(attendance.AttendanceDate),
        attendance.IsPresent);
}
