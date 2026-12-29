using PreschoolApp.DTO;
using PreschoolApp.Requests;

namespace PreschoolApp.Services.Interfaces;

public interface IChildCardService
{
    // For a parent. The card is null, and saving returns false, when they have no such accepted child.
    Task<ChildCardResponse?> GetForParentAsync(int parentId, int childId);
    Task<bool> SaveAsync(int parentId, int childId, ChildCardRequest request);
    Task<HashSet<int>> GetChildrenWithCardAsync(int parentId);

    // For the staff. Null when there is no such accepted child.
    Task<ChildCardResponse?> GetAsync(int childId);
    Task<bool> IsInGroupOfAsync(int teacherId, int childId);
}
