using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

// A teacher is a user with the Teacher role; this service adds the groups they look after.
public class TeacherService : ITeacherService
{
    private readonly PreschoolDbContext _dbContext;

    public TeacherService(PreschoolDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<TeacherResponse>> GetTeachersAsync()
    {
        var teachers = await _dbContext.Users
            .Where(u => u.Role == User.UserRole.Teacher)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .ToListAsync();

        // User.TeacherGroups is not mapped to TeacherId, so the links are read directly.
        var links = await _dbContext.Set<TeacherGroup>()
            .Select(tg => new { tg.TeacherId, tg.Group.Id, tg.Group.Name })
            .ToListAsync();
        var groups = links.ToLookup(link => link.TeacherId, link => new TeacherGroupResponse(link.Id, link.Name));

        return teachers
            .Select(t => new TeacherResponse(
                t.Id, t.FirstName, t.LastName, t.Email, groups[t.Id].OrderBy(g => g.Name).ToList()))
            .ToList();
    }

    public async Task<SetGroupsResult> SetGroupsAsync(int teacherId, IEnumerable<int> groupIds)
    {
        var isTeacher = await _dbContext.Users
            .AnyAsync(u => u.Id == teacherId && u.Role == User.UserRole.Teacher);
        if (!isTeacher) return SetGroupsResult.TeacherNotFound;

        var wanted = groupIds.ToHashSet();
        var existing = await _dbContext.Groups.CountAsync(g => wanted.Contains(g.Id));
        if (existing != wanted.Count) return SetGroupsResult.GroupNotFound;

        var links = _dbContext.Set<TeacherGroup>();
        var current = await links.Where(tg => tg.TeacherId == teacherId).ToListAsync();

        links.RemoveRange(current.Where(tg => !wanted.Contains(tg.GroupId)));
        links.AddRange(wanted
            .Except(current.Select(tg => tg.GroupId))
            .Select(groupId => new TeacherGroup { TeacherId = teacherId, GroupId = groupId }));

        await _dbContext.SaveChangesAsync();
        return SetGroupsResult.Saved;
    }
}
