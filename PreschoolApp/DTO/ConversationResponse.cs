using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record MessageResponse(int Id, PersonResponse Author, string Content, DateTime SentAt)
{
    public static MessageResponse From(Message message) =>
        new(message.Id, PersonResponse.From(message.Sender), message.Content, message.SentAt);
}

// Parent and Teachers are everyone who can read the conversation.
// Without teachers there is no one to answer, so nothing can be sent.
public record ConversationResponse(
    int ChildId, string FirstName, string LastName, IReadOnlyList<string> Groups,
    PersonResponse Parent, IReadOnlyList<PersonResponse> Teachers,
    MessageResponse? LastMessage, int UnreadCount);
