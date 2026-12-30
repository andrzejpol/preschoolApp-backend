using PreschoolApp.DTO;
using PreschoolApp.Requests;

namespace PreschoolApp.Services.Interfaces;

// Without a teacherId the methods work for an admin, who has access to every group.
public interface IAnnouncementService
{
    Task<List<AnnouncementResponse>> GetForStaffAsync(int? teacherId);

    Task<List<AnnouncementResponse>> GetForParentAsync(int parentId);

    // For parents and teachers. Authors have nothing to read in their own announcements.
    Task<int> CountUnreadAsync(int userId, bool isTeacher);

    // The groups the person may write to.
    Task<List<AnnouncementGroupResponse>> GetGroupsAsync(int? teacherId);

    // Null when the person may not write to that group.
    Task<AnnouncementResponse?> AddAsync(int authorId, int? teacherId, AnnouncementRequest request);

    // Teachers can delete only their own announcements. False when there is nothing the person may delete.
    Task<bool> DeleteAsync(int userId, int? teacherId, int announcementId);

    // False when the announcement is not for this person.
    Task<bool> MarkAsReadAsync(int userId, bool isTeacher, int announcementId);
}
