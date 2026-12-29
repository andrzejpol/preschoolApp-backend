namespace PreschoolApp.DTO;

// Group is null for the whole preschool. Parents get IsRead and the staff get the numbers;
// the other fields are null.
public record AnnouncementResponse(
    int Id, PersonResponse Author, string? Group, string Title, string Content, DateTime CreatedAt,
    bool? IsRead, int? ReadCount, int? ParentCount);

public record AnnouncementGroupResponse(int Id, string Name);
