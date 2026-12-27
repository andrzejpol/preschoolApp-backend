using PreschoolApp.Models;

namespace PreschoolApp.DTO;

// The only user data other endpoints may include. Never return User itself: it holds the password hash.
public record PersonResponse(int Id, string FirstName, string LastName)
{
    public static PersonResponse From(User user) => new(user.Id, user.FirstName, user.LastName);
}
