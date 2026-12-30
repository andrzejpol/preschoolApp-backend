namespace PreschoolApp.DTO;

// Group is null for the whole preschool. Parents and teachers get IsRead, and the staff get
// the numbers, which concern only parents. The other fields are null.
public record AnnouncementResponse(
    int Id, PersonResponse Author, string? Group, string Title, string Content, DateTime CreatedAt,
    bool? IsRead, int? ReadCount, int? ParentCount);

public record AnnouncementGroupResponse(int Id, string Name);
