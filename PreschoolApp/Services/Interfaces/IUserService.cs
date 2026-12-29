using PreschoolApp.Models;
using PreschoolApp.Requests;

namespace PreschoolApp.Services.Interfaces
{
    public enum UpdateRoleResult
    {
        Saved,
        UserNotFound,
        HasChildren
    }

    public interface IUserService
    {
        Task<List<User>> GetUsersAsync();
        // A parent with children keeps the role, because nobody else could look after them in the app.
        Task<UpdateRoleResult> UpdateRoleAsync(int id, User.UserRole role);
        Task DeleteUserAsync(int id);
        Task<bool> ExistsUserAsync(string login);
        Task<User?> GetUserAsync(int id);
        Task<User?> GetUserAsync(string email);
        Task RegisterUserAsync(RegisterUserRequest user);
    }
}

