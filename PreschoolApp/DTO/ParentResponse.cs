namespace PreschoolApp.DTO;

public record ChildResponse(int Id, string FirstName, string LastName, int Age);

public record ParentResponse(
    int Id, string FirstName, string LastName, string Email, IReadOnlyList<ChildResponse> Children);
