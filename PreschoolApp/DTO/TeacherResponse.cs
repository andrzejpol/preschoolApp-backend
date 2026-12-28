namespace PreschoolApp.DTO;

public record GroupNameResponse(int Id, string Name);

public record TeacherResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<GroupNameResponse> Groups);
