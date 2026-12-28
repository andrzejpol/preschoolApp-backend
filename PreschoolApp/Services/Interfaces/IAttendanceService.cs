using PreschoolApp.DTO;

namespace PreschoolApp.Services.Interfaces;

// A teacher works only with their own groups; a null teacherId means an admin, who sees all of them.
public interface IAttendanceService
{
    Task<List<AttendanceGroupResponse>> GetAttendanceAsync(DateOnly date, int? teacherId);

    // Returns false, and saves nothing, when any of the children is out of reach.
    Task<bool> SetAttendanceAsync(DateOnly date, int? teacherId, IReadOnlyDictionary<int, bool> presence);
}
