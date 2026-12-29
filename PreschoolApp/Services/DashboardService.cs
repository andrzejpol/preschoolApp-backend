using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class DashboardService : IDashboardService
{
    private const int DaysInWeek = 5;

    private readonly PreschoolDbContext _context;

    public DashboardService(PreschoolDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardResponse> GetAsync(DateOnly date, int? teacherId)
    {
        var accepted = _context.Students.Where(s => s.Status == Student.EnrollmentStatus.Approved);
        var inGroups = accepted.Where(s => s.StudentGroups!.Any(sg =>
            teacherId == null || sg.Group.TeacherGroups.Any(tg => tg.TeacherId == teacherId)));

        var childrenInGroups = await inGroups.CountAsync();
        var groups = await _context.Groups.CountAsync(g =>
            teacherId == null || g.TeacherGroups.Any(tg => tg.TeacherId == teacherId));
        var week = await GetWeekAsync(date, inGroups);

        if (teacherId != null)
        {
            var parents = await inGroups.Select(s => s.ParentId).Distinct().CountAsync();
            return new DashboardResponse(childrenInGroups, childrenInGroups, parents, groups, null, null, null, week);
        }

        var children = await accepted.CountAsync();
        return new DashboardResponse(
            children, childrenInGroups,
            await _context.Users.CountAsync(u => u.Role == User.UserRole.Parent),
            groups,
            await _context.Users.CountAsync(u => u.Role == User.UserRole.Teacher),
            children - childrenInGroups,
            await _context.Students.CountAsync(s => s.Status == Student.EnrollmentStatus.Pending),
            week);
    }

    private async Task<List<DashboardDayResponse>> GetWeekAsync(DateOnly date, IQueryable<Student> children)
    {
        // DayOfWeek starts on Sunday, and here Sunday ends the week.
        var monday = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        var days = Enumerable.Range(0, DaysInWeek).Select(monday.AddDays).ToList();

        // Attendance is stored as midnight UTC, see AttendanceService.
        var from = days[0].ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var to = days[^1].ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var marked = await _context.Attendances
            .Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to
                        && children.Any(c => c.StudentId == a.ChildId))
            .GroupBy(a => a.AttendanceDate)
            .Select(g => new { Day = g.Key, Present = g.Count(a => a.IsPresent), All = g.Count() })
            .ToDictionaryAsync(g => DateOnly.FromDateTime(g.Day));

        return days
            .Select(day => marked.TryGetValue(day, out var counts)
                ? new DashboardDayResponse(day, counts.Present, counts.All - counts.Present)
                : new DashboardDayResponse(day, 0, 0))
            .ToList();
    }
}
