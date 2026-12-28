namespace PreschoolApp.Models;

// A parent's notice that the child will not come on that day.
// It is separate from Attendance, which only the staff decide about.
public class Absence
{
    public int ChildId { get; set; }
    public Student Student { get; set; }
    public DateOnly Date { get; set; }
}
