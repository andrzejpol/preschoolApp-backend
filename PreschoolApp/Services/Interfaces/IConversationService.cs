using PreschoolApp.DTO;

namespace PreschoolApp.Services.Interfaces;

// A conversation about an accepted child is shared by the child's parent and the teachers of the child's groups.
// Null and false mean that the user does not take part in it.
public interface IConversationService
{
    Task<List<ConversationResponse>> GetConversationsAsync(int userId);

    Task<int> CountUnreadAsync(int userId);

    // The newest messages, or the newest ones older than the given message, from the oldest to the newest.
    Task<List<MessageResponse>?> GetMessagesAsync(int userId, int childId, int? before);

    // Also null when the child has no teacher yet.
    Task<MessageResponse?> SendAsync(int userId, int childId, string content);

    Task<bool> MarkAsReadAsync(int userId, int childId, int lastMessageId);
}
