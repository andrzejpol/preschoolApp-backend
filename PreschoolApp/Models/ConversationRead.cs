namespace PreschoolApp.Models;

// How far a person has read the conversation about a child.
public class ConversationRead
{
    public int UserId { get; set; }
    public User User { get; set; }

    public int ChildId { get; set; }
    public Student Child { get; set; }

    public int LastReadMessageId { get; set; }
}
