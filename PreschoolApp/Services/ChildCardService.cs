using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class ChildCardService : IChildCardService
{
    private readonly PreschoolDbContext _context;

    public ChildCardService(PreschoolDbContext context)
    {
        _context = context;
    }

    public async Task<ChildCardResponse?> GetForParentAsync(int parentId, int childId) =>
        await HasAcceptedChildAsync(parentId, childId) ? ChildCardResponse.From(await FindAsync(childId)) : null;

    public async Task<bool> SaveAsync(int parentId, int childId, ChildCardRequest request)
    {
        if (!await HasAcceptedChildAsync(parentId, childId)) return false;

        var card = await FindAsync(childId);
        if (card == null)
        {
            card = new ChildCard { ChildId = childId };
            _context.ChildCards.Add(card);
        }

        card.Allergies = request.Allergies?.Trim() ?? "";
        card.HealthNotes = request.HealthNotes?.Trim() ?? "";
        card.UpdatedAt = DateTime.UtcNow;
        card.People.Clear();
        card.People.AddRange(request.People.Select((person, index) => new CardPerson
        {
            Position = index,
            FullName = person.FullName.Trim(),
            Relation = person.Relation.Trim(),
            Phone = person.Phone.Trim(),
            IsEmergencyContact = person.IsEmergencyContact,
            CanPickUp = person.CanPickUp
        }));

        await _context.SaveChangesAsync();
        return true;
    }

    public Task<HashSet<int>> GetChildrenWithCardAsync(int parentId) =>
        _context.ChildCards.Where(c => c.Child.ParentId == parentId).Select(c => c.ChildId).ToHashSetAsync();

    public async Task<ChildCardResponse?> GetAsync(int childId)
    {
        var isAccepted = await _context.Students.AnyAsync(s =>
            s.StudentId == childId && s.Status == Student.EnrollmentStatus.Approved);
        return isAccepted ? ChildCardResponse.From(await FindAsync(childId)) : null;
    }

    public Task<bool> IsInGroupOfAsync(int teacherId, int childId) =>
        _context.Students.AnyAsync(s => s.StudentId == childId
            && s.StudentGroups!.Any(sg => sg.Group.TeacherGroups.Any(tg => tg.TeacherId == teacherId)));

    private Task<ChildCard?> FindAsync(int childId) =>
        _context.ChildCards.Include(c => c.People).FirstOrDefaultAsync(c => c.ChildId == childId);

    private Task<bool> HasAcceptedChildAsync(int parentId, int childId) =>
        _context.Students.AnyAsync(s =>
            s.StudentId == childId && s.ParentId == parentId && s.Status == Student.EnrollmentStatus.Approved);
}
