namespace PreschoolApp.DTO;

public record TeacherGroupResponse(int Id, string Name);

public record TeacherResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<TeacherGroupResponse> Groups);
