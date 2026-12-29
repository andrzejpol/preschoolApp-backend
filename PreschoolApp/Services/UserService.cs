using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PreschoolApp.Configuration;
using PreschoolApp.Data;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools.Interfaces;

namespace PreschoolApp.Services;

public class UserService : IUserService
{
    private readonly AuthenticationConfiguration _authenticationConfiguration;
    private readonly PreschoolDbContext _applicationDbContext;
    private readonly IPasswordHasher _passwordHasher;

    public UserService(IPasswordHasher passwordHasher, PreschoolDbContext context, AuthenticationConfiguration authConfiguraion)
    {
        _applicationDbContext = context;
        _passwordHasher = passwordHasher;
        _authenticationConfiguration = authConfiguraion;
    }

    public async Task RegisterUserAsync(RegisterUserRequest registerUserRequest)
    {
        using (IDbContextTransaction transaction = _applicationDbContext.Database.BeginTransaction())
        {
            if (await ExistsUserAsync(registerUserRequest.Email))
            {
                throw new Exception("Użytkownik o podanym adresie email już istnieje");
            }
            
            try
            {
                byte[] salt = _passwordHasher.RandomSalt(_authenticationConfiguration.SaltSize);
                string hash = _passwordHasher.Hash(registerUserRequest.Password, salt);

                User user = new User
                {
                    Email = registerUserRequest.Email,
                    FirstName = registerUserRequest.FirstName,
                    LastName = registerUserRequest.LastName,
                    PasswordHash = hash,
                    Salt = salt,
                };

                _applicationDbContext.Users.Add(user);
                await _applicationDbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("Błąd podczas rejestracji użytkownika");
            }
        }
    }
    
    public async Task<bool> ExistsUserAsync(string email)
    {
        User? user = await GetUserAsync(email);
        return user is not null;
    }
    
    public async Task<List<User>> GetUsersAsync()
    {
        return await _applicationDbContext.Users.OrderBy(x => x.Id).ToListAsync();
    }
    
    public async Task<User?> GetUserAsync(int id)
    {
        return await _applicationDbContext.Users
            .FirstOrDefaultAsync(x => x.Id == id);
    }
    
    public async Task<User?> GetUserAsync(string email)
    {
        return await _applicationDbContext.Users
            .FirstOrDefaultAsync(x => x.Email == email);
    }
    
    public async Task<UpdateRoleResult> UpdateRoleAsync(int id, User.UserRole role)
    {
        User? user = await GetUserAsync(id);
        if (user is null) return UpdateRoleResult.UserNotFound;

        // Rejected applications do not count: there is nothing left to look after.
        if (user.Role == User.UserRole.Parent && role != User.UserRole.Parent
            && await _applicationDbContext.Students.AnyAsync(s =>
                s.ParentId == id && s.Status != Student.EnrollmentStatus.Rejected))
        {
            return UpdateRoleResult.HasChildren;
        }

        user.Role = role;
        if (role != User.UserRole.Teacher)
        {
            // Someone who is no longer a teacher must not stay listed as a group's supervisor.
            var links = _applicationDbContext.Set<TeacherGroup>();
            links.RemoveRange(await links.Where(tg => tg.TeacherId == id).ToListAsync());
        }

        await _applicationDbContext.SaveChangesAsync();
        return UpdateRoleResult.Saved;
    }
    
    public async Task DeleteUserAsync(int id){}
}