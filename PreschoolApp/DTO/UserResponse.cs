using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record UserResponse(int Id, string FirstName, string LastName, string Email, string Role)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.FirstName, user.LastName, user.Email, user.Role.ToString());
}
