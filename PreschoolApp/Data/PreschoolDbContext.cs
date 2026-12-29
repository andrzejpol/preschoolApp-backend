using Microsoft.EntityFrameworkCore;
using PreschoolApp.Models;

namespace PreschoolApp.Data;

public class PreschoolDbContext: DbContext
{
    public PreschoolDbContext(DbContextOptions<PreschoolDbContext> options) : base(options) {}
    
    public DbSet<User> Users { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Attendance> Attendances { get; set; }
    public DbSet<Absence> Absences { get; set; }
    public DbSet<ChildCard> ChildCards { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<ConversationRead> ConversationReads { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    public DbSet<AnnouncementRead> AnnouncementReads { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
        });
        
        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasConversion<string>();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Event>()
            .HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedBy);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.ChildId);

        // One entry per child and day.
        modelBuilder.Entity<Attendance>()
            .HasIndex(a => new { a.ChildId, a.AttendanceDate })
            .IsUnique();

        modelBuilder.Entity<Absence>()
            .HasKey(a => new { a.ChildId, a.Date });

        modelBuilder.Entity<Absence>()
            .HasOne(a => a.Student)
            .WithMany()
            .HasForeignKey(a => a.ChildId);

        modelBuilder.Entity<ChildCard>()
            .HasOne(c => c.Child)
            .WithOne()
            .HasForeignKey<ChildCard>(c => c.ChildId);

        modelBuilder.Entity<ChildCard>()
            .HasMany(c => c.People)
            .WithOne()
            .HasForeignKey(p => p.ChildId);

        modelBuilder.Entity<Student>()
            .Property(s => s.Status)
            .HasConversion<string>();

        modelBuilder.Entity<Student>()
            .HasOne(c => c.Parent)
            .WithMany()
            .HasForeignKey(c => c.ParentId);

        modelBuilder.Entity<StudentGroup>()
            .HasKey(sg => new { sg.StudentId, sg.GroupId });

        modelBuilder.Entity<StudentGroup>()
            .HasOne(sg => sg.Student)
            .WithMany(s => s.StudentGroups)
            .HasForeignKey(sg => sg.StudentId);

        modelBuilder.Entity<StudentGroup>()
            .HasOne(sg => sg.Group)
            .WithMany(g => g.StudentGroups)
            .HasForeignKey(sg => sg.GroupId);
        
        modelBuilder.Entity<TeacherSubject>()
            .HasKey(ts => new { ts.TeacherId, ts.SubjectId });

        modelBuilder.Entity<TeacherGroup>()
            .HasKey(tg => new { tg.TeacherId, tg.GroupId });
        
        modelBuilder.Entity<TeacherGroup>()
            .HasOne(tg => tg.Teacher)
            .WithMany()
            .HasForeignKey(tg => tg.TeacherId);

        modelBuilder.Entity<TeacherGroup>()
            .HasOne(tg => tg.Group)
            .WithMany(g => g.TeacherGroups)
            .HasForeignKey(tg => tg.GroupId);
        
        modelBuilder.Entity<Review>()
            .HasOne(r => r.Student)
            .WithMany(s => s.Reviews)
            .HasForeignKey(r => r.StudentId);

        modelBuilder.Entity<Review>()
            .HasOne(r => r.User)
            .WithMany(u => u.Reviews)
            .HasForeignKey(r => r.UserId);
        
        modelBuilder.Entity<User>()
            .HasMany(u => u.SentMessages)
            .WithOne(m => m.Sender)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
        
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Child)
            .WithMany()
            .HasForeignKey(m => m.ChildId);

        // Every query asks for the newest messages of a child.
        modelBuilder.Entity<Message>()
            .HasIndex(m => new { m.ChildId, m.Id });

        modelBuilder.Entity<ConversationRead>()
            .HasKey(r => new { r.UserId, r.ChildId });

        modelBuilder.Entity<ConversationRead>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId);

        modelBuilder.Entity<ConversationRead>()
            .HasOne(r => r.Child)
            .WithMany()
            .HasForeignKey(r => r.ChildId);

        modelBuilder.Entity<Announcement>()
            .HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Never SetNull: without a group the announcement would become visible to the whole preschool.
        modelBuilder.Entity<Announcement>()
            .HasOne(a => a.Group)
            .WithMany()
            .HasForeignKey(a => a.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AnnouncementRead>()
            .HasKey(r => new { r.AnnouncementId, r.UserId });

        modelBuilder.Entity<AnnouncementRead>()
            .HasOne(r => r.Announcement)
            .WithMany()
            .HasForeignKey(r => r.AnnouncementId);

        modelBuilder.Entity<AnnouncementRead>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId);
    }
}