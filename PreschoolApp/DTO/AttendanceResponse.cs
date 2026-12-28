namespace PreschoolApp.DTO;

// IsPresent is null until someone marks the child on that day.
// AbsenceReported means that the parent said the child would not come.
public record AttendanceChildResponse(
    int Id, string FirstName, string LastName, bool? IsPresent, bool AbsenceReported);

public record AttendanceGroupResponse(int Id, string Name, IReadOnlyList<AttendanceChildResponse> Children);
