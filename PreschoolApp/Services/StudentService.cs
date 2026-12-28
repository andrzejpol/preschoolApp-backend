using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class StudentService : IStudentService
{
    private readonly PreschoolDbContext _context;

    public StudentService(PreschoolDbContext context)
    {
        _context = context;
    }

    public async Task<List<Student>> GetAllStudentsAsync()
    {
        return await _context.Students
            .Include(s => s.Parent)
            .Include(s => s.StudentGroups)!.ThenInclude(sg => sg.Group)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .ToListAsync();
    }

    public async Task<List<Student>> GetStudentsOfParentAsync(int parentId)
    {
        return await _context.Students
            .Where(s => s.ParentId == parentId)
            .OrderBy(s => s.StudentId)
            .ToListAsync();
    }

    public async Task<Student> GetStudentByIdAsync(int studentId)
    {
        return await _context.Students
            .Include(s => s.Parent)
            .Include(s => s.StudentGroups)!.ThenInclude(sg => sg.Group)
            .FirstOrDefaultAsync(s => s.StudentId == studentId);
    }

    public async Task<Student> AddStudentAsync(Student newStudent)
    {
        _context.Students.Add(newStudent);
        await _context.SaveChangesAsync();
        return newStudent;
    }

    public async Task<bool> UpdateStudentAsync(int studentId, Student updatedStudent)
    {
        var existingStudent = await _context.Students.FindAsync(studentId);
        if (existingStudent == null) return false;

        existingStudent.FirstName = updatedStudent.FirstName;
        existingStudent.LastName = updatedStudent.LastName;
        existingStudent.DateOfBirth = updatedStudent.DateOfBirth;
        existingStudent.ParentId = updatedStudent.ParentId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateStatusAsync(int studentId, Student.EnrollmentStatus status)
    {
        var student = await _context.Students
            .Include(s => s.StudentGroups)
            .FirstOrDefaultAsync(s => s.StudentId == studentId);
        if (student == null) return false;

        student.Status = status;
        // Only accepted children belong to groups.
        if (status != Student.EnrollmentStatus.Approved) student.StudentGroups!.Clear();
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<SetGroupsResult> SetGroupsAsync(int studentId, IEnumerable<int> groupIds)
    {
        var student = await _context.Students
            .Include(s => s.StudentGroups)
            .FirstOrDefaultAsync(s => s.StudentId == studentId && s.Status == Student.EnrollmentStatus.Approved);
        if (student == null) return SetGroupsResult.PersonNotFound;

        var wanted = groupIds.ToHashSet();
        var existing = await _context.Groups.CountAsync(g => wanted.Contains(g.Id));
        if (existing != wanted.Count) return SetGroupsResult.GroupNotFound;

        var current = student.StudentGroups!;
        foreach (var link in current.Where(sg => !wanted.Contains(sg.GroupId)).ToList()) current.Remove(link);
        foreach (var groupId in wanted.Except(current.Select(sg => sg.GroupId)).ToList())
        {
            current.Add(new StudentGroup { StudentId = studentId, GroupId = groupId });
        }

        await _context.SaveChangesAsync();
        return SetGroupsResult.Saved;
    }

    public async Task<bool> DeleteStudentAsync(int studentId)
    {
        var student = await _context.Students.FindAsync(studentId);
        if (student == null) return false;

        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
        return true;
    }
}
