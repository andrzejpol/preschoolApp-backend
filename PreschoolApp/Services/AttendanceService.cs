using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class AttendanceService : IAttendanceService
{
    private readonly PreschoolDbContext _context;

    public AttendanceService(PreschoolDbContext context)
    {
        _context = context;
    }

    public async Task<List<AttendanceGroupResponse>> GetAttendanceAsync(DateOnly date, int? teacherId)
    {
        var groups = await _context.Groups
            .Where(g => teacherId == null || g.TeacherGroups.Any(tg => tg.TeacherId == teacherId))
            .Include(g => g.StudentGroups).ThenInclude(sg => sg.Student)
            .OrderBy(g => g.Name)
            .ToListAsync();

        var day = ToDay(date);
        var presence = await _context.Attendances
            .Where(a => a.AttendanceDate == day)
            .ToDictionaryAsync(a => a.ChildId, a => (bool?)a.IsPresent);

        var reported = await _context.Absences
            .Where(a => a.Date == date)
            .Select(a => a.ChildId)
            .ToHashSetAsync();

        return groups
            .Select(g => new AttendanceGroupResponse(g.Id, g.Name, g.StudentGroups
                .Select(sg => sg.Student)
                .Where(s => s.Status == Student.EnrollmentStatus.Approved)
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .Select(s => new AttendanceChildResponse(
                    s.StudentId, s.FirstName, s.LastName, presence.GetValueOrDefault(s.StudentId),
                    reported.Contains(s.StudentId)))
                .ToList()))
            .ToList();
    }

    public async Task<bool> SetAttendanceAsync(DateOnly date, int? teacherId, IReadOnlyDictionary<int, bool> presence)
    {
        var childIds = presence.Keys.ToList();
        var allowed = await _context.Students.CountAsync(s =>
            childIds.Contains(s.StudentId)
            && s.Status == Student.EnrollmentStatus.Approved
            && (teacherId == null
                || s.StudentGroups!.Any(sg => sg.Group.TeacherGroups.Any(tg => tg.TeacherId == teacherId))));
        if (allowed != childIds.Count) return false;

        var day = ToDay(date);
        var existing = await _context.Attendances
            .Where(a => a.AttendanceDate == day && childIds.Contains(a.ChildId))
            .ToDictionaryAsync(a => a.ChildId);

        foreach (var (childId, isPresent) in presence)
        {
            if (existing.TryGetValue(childId, out var attendance)) attendance.IsPresent = isPresent;
            else _context.Attendances.Add(new Attendance { ChildId = childId, AttendanceDate = day, IsPresent = isPresent });
        }

        await _context.SaveChangesAsync();
        return true;
    }

    // Days are stored as midnight UTC, because PostgreSQL keeps this column in UTC.
    private static DateTime ToDay(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
