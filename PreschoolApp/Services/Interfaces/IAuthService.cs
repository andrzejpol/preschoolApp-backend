using PreschoolApp.Models;

namespace PreschoolApp.Services.Interfaces
{
    public interface IAuthService
    {
        // Returns null when the password is wrong.
        Task<string?> GenerateTokenAsync(User user, string password);
    }
}

