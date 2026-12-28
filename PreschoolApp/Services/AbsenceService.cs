using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class AbsenceService : IAbsenceService
{
    private readonly PreschoolDbContext _context;

    public AbsenceService(PreschoolDbContext context)
    {
        _context = context;
    }

    public async Task<ILookup<int, DateOnly>> GetAbsencesOfParentAsync(int parentId, DateOnly from)
    {
        var absences = await _context.Absences
            .Where(a => a.Student.ParentId == parentId && a.Date >= from)
            .ToListAsync();
        return absences.ToLookup(a => a.ChildId, a => a.Date);
    }

    public async Task<bool> ReportAsync(int parentId, int childId, DateOnly from, DateOnly to)
    {
        if (!await HasAcceptedChildAsync(parentId, childId)) return false;

        var reported = (await GetRangeAsync(childId, from, to)).Select(a => a.Date).ToHashSet();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!reported.Contains(date)) _context.Absences.Add(new Absence { ChildId = childId, Date = date });
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> WithdrawAsync(int parentId, int childId, DateOnly from, DateOnly to)
    {
        if (!await HasAcceptedChildAsync(parentId, childId)) return false;

        _context.Absences.RemoveRange(await GetRangeAsync(childId, from, to));
        await _context.SaveChangesAsync();
        return true;
    }

    private Task<List<Absence>> GetRangeAsync(int childId, DateOnly from, DateOnly to) =>
        _context.Absences.Where(a => a.ChildId == childId && a.Date >= from && a.Date <= to).ToListAsync();

    private Task<bool> HasAcceptedChildAsync(int parentId, int childId) =>
        _context.Students.AnyAsync(s =>
            s.StudentId == childId && s.ParentId == parentId && s.Status == Student.EnrollmentStatus.Approved);
}
