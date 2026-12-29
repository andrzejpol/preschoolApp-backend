using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Hubs;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

public class ConversationService : IConversationService
{
    // The frontend offers older messages when it gets a full page, so keep both numbers the same.
    private const int PageSize = 50;

    private readonly PreschoolDbContext _context;
    private readonly IHubContext<MessagesHub, IMessagesClient> _hub;

    public ConversationService(PreschoolDbContext context, IHubContext<MessagesHub, IMessagesClient> hub)
    {
        _context = context;
        _hub = hub;
    }

    // The only place that decides who takes part in a conversation.
    private IQueryable<Student> ChildrenOf(int userId) => _context.Students.Where(s =>
        s.Status == Student.EnrollmentStatus.Approved
        && (s.ParentId == userId
            || s.StudentGroups!.Any(sg => sg.Group.TeacherGroups.Any(tg => tg.TeacherId == userId))));

    private IQueryable<Message> UnreadBy(int userId)
    {
        var children = ChildrenOf(userId);
        return _context.Messages.Where(m =>
            m.SenderId != userId
            && children.Any(c => c.StudentId == m.ChildId)
            && !_context.ConversationReads.Any(r =>
                r.UserId == userId && r.ChildId == m.ChildId && r.LastReadMessageId >= m.Id));
    }

    public async Task<List<ConversationResponse>> GetConversationsAsync(int userId)
    {
        var children = await ChildrenOf(userId)
            .Include(s => s.Parent)
            .Include(s => s.StudentGroups!).ThenInclude(sg => sg.Group)
            .ThenInclude(g => g.TeacherGroups).ThenInclude(tg => tg.Teacher)
            .AsNoTracking()
            .ToListAsync();

        var childIds = children.Select(c => c.StudentId).ToList();
        var lastMessageIds = await _context.Messages
            .Where(m => childIds.Contains(m.ChildId))
            .GroupBy(m => m.ChildId)
            .Select(g => g.Max(m => m.Id))
            .ToListAsync();
        var lastMessages = await _context.Messages
            .Where(m => lastMessageIds.Contains(m.Id))
            .Include(m => m.Sender)
            .AsNoTracking()
            .ToDictionaryAsync(m => m.ChildId);
        var unread = await UnreadBy(userId)
            .GroupBy(m => m.ChildId)
            .Select(g => new { ChildId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ChildId, g => g.Count);

        return children
            .OrderByDescending(c => lastMessages.GetValueOrDefault(c.StudentId)?.Id ?? 0)
            .ThenBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new ConversationResponse(
                c.StudentId, c.FirstName, c.LastName,
                c.StudentGroups!.Select(sg => sg.Group.Name).Order().ToList(),
                PersonResponse.From(c.Parent),
                // Someone can teach two groups of the same child.
                c.StudentGroups!.SelectMany(sg => sg.Group.TeacherGroups)
                    .Select(tg => PersonResponse.From(tg.Teacher))
                    .Distinct()
                    .OrderBy(t => t.LastName).ThenBy(t => t.FirstName)
                    .ToList(),
                lastMessages.TryGetValue(c.StudentId, out var last) ? MessageResponse.From(last) : null,
                unread.GetValueOrDefault(c.StudentId)))
            .ToList();
    }

    public Task<int> CountUnreadAsync(int userId) => UnreadBy(userId).CountAsync();

    public async Task<List<MessageResponse>?> GetMessagesAsync(int userId, int childId, int? before)
    {
        if (!await ChildrenOf(userId).AnyAsync(c => c.StudentId == childId)) return null;

        var messages = await _context.Messages
            .Where(m => m.ChildId == childId && (before == null || m.Id < before))
            .OrderByDescending(m => m.Id)
            .Take(PageSize)
            .Include(m => m.Sender)
            .AsNoTracking()
            .ToListAsync();

        messages.Reverse();
        return messages.Select(MessageResponse.From).ToList();
    }

    public async Task<MessageResponse?> SendAsync(int userId, int childId, string content)
    {
        var canSend = await ChildrenOf(userId).AnyAsync(c =>
            c.StudentId == childId && c.StudentGroups!.Any(sg => sg.Group.TeacherGroups.Any()));
        if (!canSend) return null;

        var message = new Message { ChildId = childId, SenderId = userId, Content = content.Trim() };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();
        await _context.Entry(message).Reference(m => m.Sender).LoadAsync();

        // The same people as in ChildrenOf, including the sender, who may have the page open elsewhere.
        var teacherIds = await _context.Students
            .Where(s => s.StudentId == childId)
            .SelectMany(s => s.StudentGroups!).SelectMany(sg => sg.Group.TeacherGroups).Select(tg => tg.TeacherId)
            .ToListAsync();
        var parentId = await _context.Students.Where(s => s.StudentId == childId).Select(s => s.ParentId).SingleAsync();
        await NotifyAsync(childId, teacherIds.Append(parentId));

        return MessageResponse.From(message);
    }

    public async Task<bool> MarkAsReadAsync(int userId, int childId, int lastMessageId)
    {
        if (!await ChildrenOf(userId).AnyAsync(c => c.StudentId == childId)) return false;

        // Never past the last existing message, or future ones would count as read.
        var lastReadId = await _context.Messages
            .Where(m => m.ChildId == childId && m.Id <= lastMessageId)
            .MaxAsync(m => (int?)m.Id);
        if (lastReadId == null) return true;

        try
        {
            await SaveReadAsync(userId, childId, lastReadId.Value);
        }
        catch (DbUpdateException)
        {
            // The same person opened the conversation twice at once and the other request added the row.
            _context.ChangeTracker.Clear();
            await SaveReadAsync(userId, childId, lastReadId.Value);
        }

        // Updates the counter in the reader's other tabs and devices.
        await NotifyAsync(childId, [userId]);
        return true;
    }

    private Task NotifyAsync(int childId, IEnumerable<int> userIds) =>
        _hub.Clients.Users(userIds.Distinct().Select(id => id.ToString())).ConversationChanged(childId);

    private async Task SaveReadAsync(int userId, int childId, int lastReadId)
    {
        var read = await _context.ConversationReads.FindAsync(userId, childId);
        if (read == null)
        {
            read = new ConversationRead { UserId = userId, ChildId = childId };
            _context.ConversationReads.Add(read);
        }

        read.LastReadMessageId = Math.Max(read.LastReadMessageId, lastReadId);
        await _context.SaveChangesAsync();
    }
}
