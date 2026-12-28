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

    public async Task<bool> ReportAsync(int parentId, int childId, DateOnly date)
    {
        if (!await HasAcceptedChildAsync(parentId, childId)) return false;

        if (await _context.Absences.FindAsync(childId, date) == null)
        {
            _context.Absences.Add(new Absence { ChildId = childId, Date = date });
            await _context.SaveChangesAsync();
        }

        return true;
    }

    public async Task<bool> WithdrawAsync(int parentId, int childId, DateOnly date)
    {
        if (!await HasAcceptedChildAsync(parentId, childId)) return false;

        var absence = await _context.Absences.FindAsync(childId, date);
        if (absence != null)
        {
            _context.Absences.Remove(absence);
            await _context.SaveChangesAsync();
        }

        return true;
    }

    private Task<bool> HasAcceptedChildAsync(int parentId, int childId) =>
        _context.Students.AnyAsync(s =>
            s.StudentId == childId && s.ParentId == parentId && s.Status == Student.EnrollmentStatus.Approved);
}
