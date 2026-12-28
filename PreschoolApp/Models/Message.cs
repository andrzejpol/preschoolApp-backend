using System.ComponentModel.DataAnnotations;

namespace PreschoolApp.Models;

// A message belongs to a conversation about one child, not to a pair of people:
// everyone who takes part in it can read it. See ConversationService.
public class Message : BaseEntity
{
    public int ChildId { get; set; }
    public Student Child { get; set; }

    public int SenderId { get; set; }
    public User Sender { get; set; }

    [MaxLength(2000)]
    public string Content { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
