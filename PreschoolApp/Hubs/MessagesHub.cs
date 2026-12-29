using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PreschoolApp.Models;

namespace PreschoolApp.Hubs;

// Tells people that a conversation or announcements have changed. The content never goes this way:
// clients fetch it from the controllers, which check who may read it.
[Authorize(Roles = Roles.Everyone)]
public class MessagesHub : Hub<IMessagesClient>
{
    public const string Path = "/api/hubs/messages";
}

public interface IMessagesClient
{
    Task ConversationChanged(int childId);
    Task AnnouncementsChanged();
}

// SignalR looks for a different claim by default.
public class UserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.FindFirst("Id")?.Value;
}
