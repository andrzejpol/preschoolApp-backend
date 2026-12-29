using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Hubs;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class AnnouncementService : IAnnouncementService
{
    private readonly PreschoolDbContext _context;
    private readonly IHubContext<MessagesHub, IMessagesClient> _hub;

    public AnnouncementService(PreschoolDbContext context, IHubContext<MessagesHub, IMessagesClient> hub)
    {
        _context = context;
        _hub = hub;
    }

    private class Recipient
    {
        public int AnnouncementId { get; init; }
        public int ParentId { get; init; }
    }

    // The only place that decides which parents an announcement is for. It follows the current groups,
    // so the number of readers never exceeds the number of parents.
    private IQueryable<Recipient> Recipients =>
        from announcement in _context.Announcements
        from user in _context.Users
        where user.Role == User.UserRole.Parent && _context.Students.Any(s =>
            s.ParentId == user.Id
            && s.Status == Student.EnrollmentStatus.Approved
            && (announcement.GroupId == null || s.StudentGroups!.Any(sg => sg.GroupId == announcement.GroupId)))
        select new Recipient { AnnouncementId = announcement.Id, ParentId = user.Id };

    private IQueryable<Announcement> ForParent(int parentId)
    {
        var recipients = Recipients;
        return _context.Announcements.Where(a =>
            recipients.Any(r => r.AnnouncementId == a.Id && r.ParentId == parentId));
    }

    private IQueryable<Group> GroupsOf(int? teacherId) =>
        _context.Groups.Where(g => teacherId == null || g.TeacherGroups.Any(tg => tg.TeacherId == teacherId));

    public Task<List<AnnouncementResponse>> GetForStaffAsync(int? teacherId)
    {
        var groups = GroupsOf(teacherId);
        return ToStaffResponsesAsync(_context.Announcements.Where(a =>
            a.GroupId == null || groups.Any(g => g.Id == a.GroupId)));
    }

    private Task<List<AnnouncementResponse>> ToStaffResponsesAsync(IQueryable<Announcement> announcements)
    {
        var recipients = Recipients;
        return announcements
            .OrderByDescending(a => a.Id)
            .Select(a => new AnnouncementResponse(
                a.Id, new PersonResponse(a.Author.Id, a.Author.FirstName, a.Author.LastName),
                a.Group == null ? null : a.Group.Name, a.Title, a.Content, a.CreatedAt,
                null,
                recipients.Count(r => r.AnnouncementId == a.Id && _context.AnnouncementReads.Any(read =>
                    read.AnnouncementId == a.Id && read.UserId == r.ParentId)),
                recipients.Count(r => r.AnnouncementId == a.Id)))
            .ToListAsync();
    }

    public Task<List<AnnouncementResponse>> GetForParentAsync(int parentId) =>
        ForParent(parentId)
            .OrderByDescending(a => a.Id)
            .Select(a => new AnnouncementResponse(
                a.Id, new PersonResponse(a.Author.Id, a.Author.FirstName, a.Author.LastName),
                a.Group == null ? null : a.Group.Name, a.Title, a.Content, a.CreatedAt,
                _context.AnnouncementReads.Any(r => r.AnnouncementId == a.Id && r.UserId == parentId),
                null, null))
            .ToListAsync();

    public Task<int> CountUnreadAsync(int parentId) =>
        ForParent(parentId).CountAsync(a =>
            !_context.AnnouncementReads.Any(r => r.AnnouncementId == a.Id && r.UserId == parentId));

    public Task<List<AnnouncementGroupResponse>> GetGroupsAsync(int? teacherId) =>
        GroupsOf(teacherId)
            .OrderBy(g => g.Name)
            .Select(g => new AnnouncementGroupResponse(g.Id, g.Name))
            .ToListAsync();

    public async Task<AnnouncementResponse?> AddAsync(int authorId, int? teacherId, AnnouncementRequest request)
    {
        var canWrite = request.GroupId == null
            ? teacherId == null
            : await GroupsOf(teacherId).AnyAsync(g => g.Id == request.GroupId);
        if (!canWrite) return null;

        var announcement = new Announcement
        {
            AuthorId = authorId, GroupId = request.GroupId,
            Title = request.Title.Trim(), Content = request.Content.Trim()
        };
        _context.Announcements.Add(announcement);
        await _context.SaveChangesAsync();

        var parentIds = await GetParentIdsAsync(announcement.Id);
        await NotifyAsync(parentIds.Append(authorId));

        return (await ToStaffResponsesAsync(_context.Announcements.Where(a => a.Id == announcement.Id))).Single();
    }

    public async Task<bool> DeleteAsync(int userId, int? teacherId, int announcementId)
    {
        var announcement = await _context.Announcements.SingleOrDefaultAsync(a =>
            a.Id == announcementId && (teacherId == null || a.AuthorId == teacherId));
        if (announcement == null) return false;

        // Afterwards there would be no way to tell who has it on the screen.
        var parentIds = await GetParentIdsAsync(announcementId);
        _context.Announcements.Remove(announcement);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else has just deleted it.
            return false;
        }

        await NotifyAsync(parentIds.Append(announcement.AuthorId).Append(userId));
        return true;
    }

    public async Task<bool> MarkAsReadAsync(int parentId, int announcementId)
    {
        var authorId = await ForParent(parentId)
            .Where(a => a.Id == announcementId)
            .Select(a => (int?)a.AuthorId)
            .SingleOrDefaultAsync();
        if (authorId == null) return false;
        if (await IsReadAsync(parentId, announcementId)) return true;

        _context.AnnouncementReads.Add(new AnnouncementRead { AnnouncementId = announcementId, UserId = parentId });
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The same parent opened it twice at once and the other request added the row,
            // or the announcement has just been deleted.
            _context.ChangeTracker.Clear();
            if (!await _context.Announcements.AnyAsync(a => a.Id == announcementId)) return false;
            if (!await IsReadAsync(parentId, announcementId)) throw;
        }

        // The author sees the new number, and the counter changes in the parent's other tabs.
        await NotifyAsync([parentId, authorId.Value]);
        return true;
    }

    private Task<bool> IsReadAsync(int parentId, int announcementId) =>
        _context.AnnouncementReads.AnyAsync(r => r.AnnouncementId == announcementId && r.UserId == parentId);

    private Task<List<int>> GetParentIdsAsync(int announcementId) =>
        Recipients.Where(r => r.AnnouncementId == announcementId).Select(r => r.ParentId).ToListAsync();

    private Task NotifyAsync(IEnumerable<int> userIds) =>
        _hub.Clients.Users(userIds.Distinct().Select(id => id.ToString())).AnnouncementsChanged();
}
